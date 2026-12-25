using System;
using Shredsquatch.Player;
using Shredsquatch.Tricks;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What each look of a long rail stands for: how high it is ridden, how sharply it may follow
    /// the snow, the rail type it grinds as and what the HUD calls it. Engine-free.
    /// </summary>
    public static class RailLineLooks
    {
        /// <summary>Most points one ride of a whole long rail of up to CapLength pays, before multipliers.</summary>
        public const int Cap = 4000;
        public const double CapLength = 120;

        /// <summary>Most points one ride of a whole long rail this long (m) pays, before multipliers: as much a metre as a 120 m one.</summary>
        public static int CapFor(double length) => (int)(Cap * Math.Max(1.0, length / CapLength));

        /// <summary>The first line group long rails use: over the town's and the tests' small numbers, under the lifts' (LiftDirector, from 1 &lt;&lt; 24).</summary>
        public const int FirstGroup = 1 << 22;

        /// <summary>The salt a line group is hashed with.</summary>
        public const int SaltGroup = 239;

        /// <summary>The riding height over the snow (m).</summary>
        public static double Height(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.FallenTrees: return 0.65;
                case RailLineLook.SplitRailFence: return 0.95;
                case RailLineLook.SnowFence: return 1.1;
                case RailLineLook.RopeLine: return 1.0;
                case RailLineLook.IceFin: return 0.8;
                case RailLineLook.SteelCable: return 0.9;
                case RailLineLook.Pipe: return 0.9;
                case RailLineLook.Handrail: return 0.95;
                case RailLineLook.RoofRidge: return 0.7;
                case RailLineLook.MineRail: return 0.6;
                default: return 0.9;
            }
        }

        /// <summary>
        /// The sharpest it bends in height from one 8 m stretch to the next (degrees). A snow fence is
        /// stretched nearly straight from mogul to mogul, so it runs over the bumps, not up and down them.
        /// </summary>
        public static double Bend(RailLineLook look)
        {
            return look == RailLineLook.SnowFence ? 4.0 : 9.0;
        }

        /// <summary>The rail type it grinds as (GrindLineRules' pay by the metre).</summary>
        public static RailType Type(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.FallenTrees: return RailType.FallenPine;
                case RailLineLook.SplitRailFence: return RailType.FenceRail;
                case RailLineLook.SnowFence: return RailType.FenceRail;
                case RailLineLook.RopeLine: return RailType.Cable;
                case RailLineLook.IceFin: return RailType.MetalBarrier;
                case RailLineLook.SteelCable: return RailType.Cable;
                case RailLineLook.Pipe: return RailType.PipeRail;
                case RailLineLook.Handrail: return RailType.PipeRail;
                case RailLineLook.RoofRidge: return RailType.CabinRidge;
                case RailLineLook.MineRail: return RailType.MetalBarrier;
                default: return RailType.LogPile;
            }
        }

        /// <summary>What the HUD calls a ride of it.</summary>
        public static string Name(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.FallenTrees: return "Fallen Trees";
                case RailLineLook.SplitRailFence: return "Fence Line";
                case RailLineLook.SnowFence: return "Snow Fence";
                case RailLineLook.RopeLine: return "Rope Line";
                case RailLineLook.IceFin: return "Ice Fin";
                case RailLineLook.SteelCable: return "Steel Cable";
                case RailLineLook.Pipe: return "Long Pipe";
                case RailLineLook.Handrail: return "Handrail";
                case RailLineLook.RoofRidge: return "Roof Ridge";
                case RailLineLook.MineRail: return "Mine Rail";
                default: return "Log Line";
            }
        }

        /// <summary>Half the width (m) of what a rider beside it runs into (FenceBoxes); 0 for a roof's ridge, which has the roof under it, and for a mine's rail, too low to stop anybody.</summary>
        public static float BodyHalf(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.FallenTrees: return 0.32f;
                case RailLineLook.BoulderLogs: return 0.35f;
                case RailLineLook.Pipe: return 0.25f;
                case RailLineLook.IceFin: return 0.3f;
                case RailLineLook.RoofRidge:
                case RailLineLook.MineRail: return 0f;
                default: return FenceBoxes.ThinHalf;
            }
        }

        /// <summary>What a knock on its side sounds like.</summary>
        public static FenceMaterial Material(RailLineLook look)
        {
            switch (look)
            {
                case RailLineLook.Pipe:
                case RailLineLook.SteelCable:
                case RailLineLook.MineRail:
                case RailLineLook.Handrail: return FenceMaterial.Metal;
                case RailLineLook.SnowFence:
                case RailLineLook.RopeLine:
                case RailLineLook.IceFin: return FenceMaterial.Net;
                default: return FenceMaterial.Wood;
            }
        }

        /// <summary>
        /// The line group of a long rail that starts at this course x and z: the same every time, never
        /// 0, and from FirstGroup up to twice that, clear of the lifts' groups.
        /// </summary>
        public static int GroupOf(double x, double z)
        {
            int a = unchecked((int)(long)Math.Floor(x * 8.0)), b = unchecked((int)(long)Math.Floor(z * 8.0));
            return FirstGroup + (int)(TerrainFeatures.Hash(0, a, b, SaltGroup) % FirstGroup);
        }
    }
}
