using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Modes
{
    /// <summary>One rock's place in a group: metres right of and down the slope from the group's middle, and its size.</summary>
    public struct RockfallSlot
    {
        public float X, Z;
        public float Radius;
        public float Phase;
        public int Variant;
    }

    /// <summary>
    /// How the rocks of a group lie about one another: one great rock leading down the slope and ever
    /// smaller ones round and behind it, each jostling a little about its place and never touching another. A group
    /// rolling down a gully always leaves a clear way through, GateWidth between the rocks either
    /// side of it whatever they do; one off a wall keeps to a strip along that wall and leaves the rest of
    /// the floor. Engine-free, and the same for the same random numbers.
    /// </summary>
    public static class RockfallFormation
    {
        /// <summary>The most rocks a group can have.</summary>
        public const int MaxRocks = 8;

        /// <summary>Half the width of a rolling group, and of one off a wall (m).</summary>
        public const float HalfWidth = 8f, WallHalfWidth = 6f;

        /// <summary>The way through a rolling group (m, from rock to rock), and how far to one side of the group's middle it is.</summary>
        public const float GateWidth = 5f, GateOffMin = 2.5f, GateOffMax = 4.5f;

        /// <summary>The leader's radius (m); no rock is smaller than MinRadius.</summary>
        public const float LeaderMin = 1.6f, LeaderMax = 2.1f, MinRadius = 0.4f;

        /// <summary>The leader's radius from Hard on (m).</summary>
        public const float GreatMin = 1.9f, GreatMax = 2.6f;

        // The leader's radius that the others round a great one are shares of
        private const float GreatOthers = 1.85f;

        /// <summary>How far a rock strays from its place, across and along (m).</summary>
        public const float JostleX = 0.3f, JostleZ = 0.6f;

        // How fast it strays (radians a second), each way its own
        private const float JostleRateX = 1.9f, JostleRateZ = 1.3f;

        // The others' size, as shares of the leader's, give or take SizeSpread
        private static readonly float[] Sizes = { 1f, 0.72f, 0.55f, 0.42f, 0.33f, 0.27f, 0.22f, 0.20f };
        private const float SizeSpread = 0.08f;

        private const float Spare = 0.1f;           // m always between two rocks
        private const float Shear = 0.53f;          // metres across a metre down: a gully's sharpest bend
        private const float LeadDepth = 2f;         // the leader is within this of the front
        private const int Tries = 80;          // spots tried for a rock, and layouts for a group
        private const int Layouts = 5;

        /// <summary>How deep a group of count rocks is down the slope (m).</summary>
        public static float Depth(int count) => 7f + Math.Min(count, MaxRocks);

        /// <summary>Where a rock is about its place, age seconds after it broke loose.</summary>
        public static float OffsetX(float phase, float age) => JostleX * MathF.Sin(age * JostleRateX + phase);

        public static float OffsetZ(float phase, float age) => JostleZ * MathF.Sin(age * JostleRateZ + phase * 1.7f);

        /// <summary>
        /// Lays out count rocks into output (cleared first), biggest first; a rock that finds no room, layout after layout, is left out.
        /// open is the side the way through is on, -1 or 1: in a rolling group gateX is its middle, for one off a wall
        /// it is just beyond the strip. great: the leader is one of GreatMin to GreatMax. wallHalf: half the width of the strip off a wall.
        /// deepAs: as deep as a group of this many rocks, if that is more than count.
        /// </summary>
        public static void Fill(ref ArtRandom random, int count, bool wall, int open, List<RockfallSlot> output, out float gateX,
            bool great = false, float wallHalf = WallHalfWidth, int deepAs = 0)
        {
            count = Math.Max(1, Math.Min(MaxRocks, count));
            gateX = 0f;
            for (int k = 0; k < Layouts; k++)
            {
                output.Clear();
                gateX = open * (wall ? wallHalf + 0.5f * GateWidth : random.Range(GateOffMin, GateOffMax));
                LayOut(ref random, count, wall, open, gateX, output, great, wallHalf, Math.Max(count, deepAs));
                if (output.Count == count) return;
            }
        }

        private static void LayOut(ref ArtRandom random, int count, bool wall, int open, float gateX, List<RockfallSlot> output, bool great, float wallHalf, int deepAs)
        {
            float half = wall ? wallHalf : HalfWidth;
            float front = 0.5f * Depth(deepAs);
            float leader = random.Range(great ? GreatMin : LeaderMin, great ? GreatMax : LeaderMax);
            // Round a great one the others are no larger than round any: there is no room for them
            float others = great ? GreatOthers : leader;
            int firstVariant = random.Range(0, RollingRockArt.Variants);
            for (int k = 0; k < count; k++)
            {
                float radius = k == 0 ? leader : Math.Max(MinRadius, others * Sizes[k] * random.Range(1f - SizeSpread, 1f + SizeSpread));
                float reach = half - radius - JostleX;
                float clear = 0.5f * GateWidth + radius + JostleX;
                for (int t = 0; t < Tries; t++)
                {
                    float x = random.Range(-reach, reach);
                    float z = k == 0 ? front - random.Range(0f, LeadDepth) : random.Range(-front, front);
                    if (!wall && Math.Abs(x - gateX) < clear) continue;

                    // The great one takes the wide side of the way through
                    if (k == 0 && !wall && (x - gateX) * open > 0f) continue;
                    if (Crowds(output, x, z, radius)) continue;

                    output.Add(new RockfallSlot
                    {
                        X = x,
                        Z = z,
                        Radius = radius,
                        Phase = random.Range(0f, 2f * MathF.PI),
                        // Eight shapes and at most eight rocks: none twice
                        Variant = (firstVariant + k * 3) % RollingRockArt.Variants
                    });
                    break;
                }
            }
        }

        // Whether a rock there could touch another, however the two jostle and the gully bends
        private static bool Crowds(List<RockfallSlot> slots, float x, float z, float radius)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                float along = Math.Abs(slots[i].Z - z), across = Math.Abs(slots[i].X - x);
                float dz = Math.Max(0f, along - 2f * JostleZ);
                float dx = Math.Max(0f, across - 2f * JostleX - Shear * (along + 2f * JostleZ));
                float apart = slots[i].Radius + radius + Spare;
                if (dx * dx + dz * dz < apart * apart) return true;
            }
            return false;
        }
    }
}
