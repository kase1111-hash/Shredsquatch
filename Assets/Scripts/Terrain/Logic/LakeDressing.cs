using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>One clump of reeds on the lake's shore, in course metres.</summary>
    public struct LakeReeds
    {
        public double X, Z;

        /// <summary>Radians, and how tall against the model.</summary>
        public float Yaw, Size;
        public int Variant;

        /// <summary>Left out in the light build.</summary>
        public bool Extra;
    }

    /// <summary>One crack in the thick ice, or the line of a pressure ridge: points a few metres apart, in course metres.</summary>
    public sealed class LakeLine
    {
        public readonly List<(double X, double Z)> Points = new List<(double X, double Z)>();
        public uint Shape;
    }

    /// <summary>
    /// What lies about on the frozen lake and has nothing to do with the ride: reeds along the shore, cracks
    /// frozen fast in the thick ice, bubbles under it by the shore, and three low pressure ridges. All of it is
    /// only drawn. Pure in the seed and the place, so a chunk built again looks the same; everything asked for
    /// lies inside the rectangle, for the snow's height is only known there. No UnityEngine.
    /// </summary>
    public static class LakeDressing
    {
        private const int SaltCrack = 421, SaltReed = 422, SaltBubble = 423, SaltRidge = 424, SaltTurn = 425;

        private const double ReedStep = 6, CrackStep = 32, BubbleStep = 16;

        /// <summary>Nothing of this lies nearer the safe line than this (m): the way down stays plain to see.</summary>
        public const double KeepFromSafe = 18;

        /// <summary>Adds the clumps of reeds standing in the rectangle: along the snow's edge, a clump or a gap, none by the way in and out or where people have a place.</summary>
        public static void ReedsInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeReeds> output)
        {
            if (!LakeLayout.Reaches(minZ, maxZ)) return;
            for (int a = (int)Math.Floor(minX / ReedStep); a * ReedStep < maxX; a++)
            {
                for (int b = (int)Math.Floor(minZ / ReedStep); b * ReedStep < maxZ; b++)
                {
                    uint shape = TerrainFeatures.Hash(seed, a, b, SaltReed);
                    double x = (a + 0.15 + 0.7 * (shape & 0xFF) / 255.0) * ReedStep, z = (b + 0.15 + 0.7 * (shape >> 8 & 0xFF) / 255.0) * ReedStep;
                    if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;
                    double shore = LakeLayout.Shore(seed, x, z);
                    if (!(shore > -2.5 && shore < 6)) continue;
                    if (TerrainFeatures.ValueNoise(seed, a * 0.31, b * 0.31, SaltReed) < 0.45) continue;
                    if (Math.Abs(x - LakeLayout.SafeX(seed, x, z)) < KeepFromSafe || InAPlace(seed, x, z, 2)) continue;
                    output.Add(new LakeReeds
                    {
                        X = x, Z = z, Yaw = (float)(2 * Math.PI * (shape >> 16 & 0xFF) / 256.0), Size = 0.9f + 0.6f * (shape >> 24 & 0xF) / 15f,
                        Variant = (int)(shape >> 28 & 3), Extra = (shape >> 30 & 1) != 0
                    });
                }
            }
        }

        /// <summary>Adds the old cracks in the thick ice that start in the rectangle, each as far as it stays on thick ice and inside.</summary>
        public static void CracksInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeLine> output)
        {
            if (!LakeLayout.Reaches(minZ, maxZ)) return;
            for (int a = (int)Math.Floor(minX / CrackStep); a * CrackStep < maxX; a++)
            {
                for (int b = (int)Math.Floor(minZ / CrackStep); b * CrackStep < maxZ; b++)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        uint shape = TerrainFeatures.Hash(seed, a * 2 + k, b, SaltCrack);
                        if ((shape & 0xF) < 4) continue;
                        double x = (a + (shape >> 4 & 0xFF) / 255.0) * CrackStep, z = (b + (shape >> 12 & 0xFF) / 255.0) * CrackStep;
                        double way = 2 * Math.PI * (shape >> 20 & 0xFF) / 256.0;
                        var line = new LakeLine { Shape = shape };
                        for (int i = 0; i < 8; i++)
                        {
                            if (x < minX || x > maxX || z < minZ || z > maxZ || !Thick(seed, x, z)) break;
                            line.Points.Add((x, z));
                            uint turn = TerrainFeatures.Hash(seed, a * 2 + k, b * 16 + i, SaltTurn);
                            way += ((turn & 0xFF) / 127.5 - 1) * 0.6;
                            double step = 1.8 + 2.6 * (turn >> 8 & 0xFF) / 255.0;
                            x += Math.Sin(way) * step;
                            z += Math.Cos(way) * step;
                        }
                        if (line.Points.Count > 2) output.Add(line);
                    }
                }
            }
        }

        /// <summary>Adds the spots where bubbles are frozen in, as (x, z, a number to scatter them by): over the shallows, inside the shore.</summary>
        public static void BubblesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<(double X, double Z, uint Shape)> output)
        {
            if (!LakeLayout.Reaches(minZ, maxZ)) return;
            for (int a = (int)Math.Floor(minX / BubbleStep); a * BubbleStep < maxX; a++)
            {
                for (int b = (int)Math.Floor(minZ / BubbleStep); b * BubbleStep < maxZ; b++)
                {
                    uint shape = TerrainFeatures.Hash(seed, a, b, SaltBubble);
                    if ((shape & 7) < 3) continue;
                    double x = (a + 0.5 + 0.7 * ((shape >> 3 & 0xFF) / 255.0 - 0.5)) * BubbleStep, z = (b + 0.5 + 0.7 * ((shape >> 11 & 0xFF) / 255.0 - 0.5)) * BubbleStep;
                    if (x < minX + 1 || x > maxX - 1 || z < minZ + 1 || z > maxZ - 1) continue;
                    double shore = LakeLayout.Shore(seed, x, z);
                    if (shore > -4 || shore < -34 || !Thick(seed, x, z)) continue;
                    output.Add((x, z, shape));
                }
            }
        }

        // Where a ridge may lie, metres into the section, and how long one is
        private static readonly double[] RidgeFrom = { 150, 610, 880 };
        private const double RidgeWander = 70, RidgeStep = 2.5;
        private const int RidgeSteps = 30;

        /// <summary>Adds the pieces of the lake's pressure ridges in the rectangle: where two plates pushed up a low line of broken ice. None on the safe line, near thin ice or in anybody's place.</summary>
        public static void RidgesInRect(int seed, double minX, double minZ, double maxX, double maxZ, List<LakeLine> output)
        {
            if (!LakeLayout.Reaches(minZ, maxZ)) return;
            for (int cycle = Math.Max(0, CourseMap.CycleOf(minZ)); cycle <= CourseMap.CycleOf(maxZ); cycle++)
            {
                double top = CourseMap.SectionStart(CourseSection.Lake, cycle);
                for (int lane = LakeLayout.LaneOf(minX); lane <= LakeLayout.LaneOf(maxX); lane++)
                {
                    for (int i = 0; i < RidgeFrom.Length; i++)
                    {
                        uint shape = TerrainFeatures.Hash(seed, lane * 4 + i, cycle, SaltRidge);
                        double x = LakeLayout.LaneX(lane) + 150 * ((shape & 0xFF) / 127.5 - 1) - 0.5 * RidgeSteps * RidgeStep;
                        double z = top + RidgeFrom[i] + RidgeWander * (shape >> 8 & 0xFF) / 255.0;
                        double lean = 0.5 * ((shape >> 16 & 0xFF) / 127.5 - 1);
                        LakeLine line = null;
                        for (int k = 0; k <= RidgeSteps; k++)
                        {
                            uint nudge = TerrainFeatures.Hash(seed, (lane * 4 + i) * 64 + k, cycle, SaltRidge);
                            double px = x + k * RidgeStep, pz = z + lean * k * RidgeStep + 1.1 * ((nudge & 0xFF) / 127.5 - 1);
                            bool here = px >= minX && px <= maxX && pz >= minZ && pz <= maxZ && MayRidge(seed, px, pz);
                            if (!here)
                            {
                                line = null;
                                continue;
                            }
                            if (line == null) output.Add(line = new LakeLine { Shape = shape + (uint)k });
                            line.Points.Add((px, pz));
                        }
                    }
                }
            }
        }

        private static bool MayRidge(int seed, double x, double z)
        {
            return Thick(seed, x, z) && LakeLayout.Shore(seed, x, z) < -10 && Math.Abs(x - LakeLayout.SafeX(seed, x, z)) > KeepFromSafe
                && !LakeLayout.ThinWithin(seed, x, z, 30, out _) && !InAPlace(seed, x, z, 6);
        }

        private static bool Thick(int seed, double x, double z) => LakeLayout.IceAt(seed, x, z) > 0 && !LakeLayout.ThinAt(seed, x, z);

        private static readonly List<LakeArea> _areas = new List<LakeArea>();

        private static bool InAPlace(int seed, double x, double z, double room)
        {
            _areas.Clear();
            LakeLayout.AreasInRect(seed, x - room, z - room, x + room, z + room, _areas);
            return _areas.Count > 0;
        }
    }
}
