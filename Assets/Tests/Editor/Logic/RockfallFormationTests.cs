using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How the rocks of a group lie about one another (RockfallFormation): one great one in front and clearly
    /// smaller ones about it, never touching however they jostle or the gully bends, with a clear way
    /// through a rolling group and everything on one side in a spill.
    /// </summary>
    [TestFixture]
    public class RockfallFormationTests
    {
        private const int Layouts = 1500;

        private static List<RockfallSlot> Fill(int seed, int count, bool wall, int open, out float gate,
            bool great = false, float wallHalf = RockfallFormation.WallHalfWidth, int deepAs = 0)
        {
            var random = new ArtRandom(seed);
            var slots = new List<RockfallSlot>();
            RockfallFormation.Fill(ref random, count, wall, open, slots, out gate, great, wallHalf, deepAs);
            return slots;
        }

        [Test]
        public void EveryRock_FindsItsPlace_AllButOnceInAHundred()
        {
            for (int count = 3; count <= RockfallFormation.MaxRocks; count++)
            {
                foreach (bool great in new[] { false, true })
                foreach (bool wall in new[] { false, true })
                {
                    int missing = 0;
                    for (int seed = 1; seed <= Layouts; seed++)
                    {
                        int placed = Fill(seed, count, wall, seed % 2 == 0 ? 1 : -1, out _, great).Count;
                        // Three or four round a great one, which only fall where there is no room for more, may do without two
                        Assert.GreaterOrEqual(placed, great && count < 5 ? count - 2 : count - 1, $"count {count} wall {wall} great {great} seed {seed}");
                        missing += count - placed;
                    }
                    Assert.Less(missing, 0.01 * Layouts, $"count {count} wall {wall} great {great}");
                }
            }
        }

        [Test]
        public void TheRocks_AreClearlyDifferentSizes_AndShapes()
        {
            for (int count = 3; count <= RockfallFormation.MaxRocks; count++)
            {
                foreach (bool great in new[] { false, true })
                for (int seed = 1; seed <= Layouts; seed++)
                {
                    List<RockfallSlot> slots = Fill(seed, count, false, 1, out _, great);
                    string at = $"count {count} great {great} seed {seed}";
                    if (great) Assert.That(slots[0].Radius, Is.InRange(RockfallFormation.GreatMin, RockfallFormation.GreatMax), at);
                    else Assert.That(slots[0].Radius, Is.InRange(RockfallFormation.LeaderMin, RockfallFormation.LeaderMax), at);
                    var shapes = new HashSet<int>();
                    for (int i = 0; i < slots.Count; i++)
                    {
                        Assert.IsTrue(shapes.Add(slots[i].Variant), at + ": two of one shape");
                        Assert.That(slots[i].Variant, Is.InRange(0, RollingRockArt.Variants - 1), at);
                        Assert.GreaterOrEqual(slots[i].Radius, RockfallFormation.MinRadius, at);
                        if (i > 0) Assert.LessOrEqual(slots[i].Radius, 0.8f * slots[0].Radius, at + ": one great one");
                    }
                    if (slots.Count >= 5) Assert.GreaterOrEqual(slots[0].Radius / slots[slots.Count - 1].Radius, 2.5f, at);
                }
            }
        }

        [Test]
        public void AWayThrough_IsAlwaysOpen_WhateverTheRocksDo()
        {
            for (int count = 3; count <= RockfallFormation.MaxRocks; count++)
            {
                foreach (bool great in new[] { false, true })
                for (int seed = 1; seed <= Layouts; seed++)
                {
                    int open = seed % 2 == 0 ? 1 : -1;
                    List<RockfallSlot> slots = Fill(seed, count, false, open, out float gate, great);
                    string at = $"count {count} great {great} seed {seed}";
                    Assert.That(gate * open, Is.InRange(RockfallFormation.GateOffMin, RockfallFormation.GateOffMax), at);
                    foreach (RockfallSlot s in slots)
                    {
                        Assert.LessOrEqual(Math.Abs(s.X) + s.Radius + RockfallFormation.JostleX, RockfallFormation.HalfWidth + 1e-3f, at);
                        Assert.LessOrEqual(Math.Abs(s.Z), 0.5f * RockfallFormation.Depth(count) + 1e-3f, at);
                        Assert.GreaterOrEqual(Math.Abs(s.X - gate) - s.Radius - RockfallFormation.JostleX, 0.5f * RockfallFormation.GateWidth - 1e-3f, at);
                    }

                    // The great one leads, on the wide side
                    Assert.Greater(slots[0].Z, 0.5f * RockfallFormation.Depth(count) - 2.01f, at);
                    Assert.Less((slots[0].X - gate) * open, 0f, at);

                    slots = Fill(seed, count, true, open, out gate, great);
                    foreach (RockfallSlot s in slots)
                    {
                        Assert.LessOrEqual(Math.Abs(s.X) + s.Radius + RockfallFormation.JostleX, RockfallFormation.WallHalfWidth + 1e-3f, at + " off a wall");
                    }
                    Assert.Greater(gate * open, RockfallFormation.WallHalfWidth, at + ": a spill's way past is beside it");
                }
            }
        }

        [Test]
        public void ANarrowStrip_HoldsItsRocks()
        {
            // Half a group, as deep as the whole one: what comes off each wall when both let go
            const float half = 3.75f;
            foreach ((int count, int deepAs) in new[] { (3, 6), (4, 8) })
            foreach (bool great in new[] { false, true })
            {
                int missing = 0;
                for (int seed = 1; seed <= Layouts; seed++)
                {
                    List<RockfallSlot> slots = Fill(seed, count, true, seed % 2 == 0 ? 1 : -1, out _, great, half, deepAs);
                    string at = $"count {count} great {great} seed {seed}";
                    missing += count - slots.Count;
                    foreach (RockfallSlot s in slots)
                    {
                        Assert.LessOrEqual(Math.Abs(s.X) + s.Radius + RockfallFormation.JostleX, half + 1e-3f, at);
                        Assert.LessOrEqual(Math.Abs(s.Z), 0.5f * RockfallFormation.Depth(deepAs) + 1e-3f, at);
                    }
                }
                Assert.Less(missing, 0.01 * Layouts, $"count {count} great {great}");
            }
        }

        [Test]
        public void NoTwoRocks_EverTouch_ThoughTheyJostleAndTheGullyBends()
        {
            foreach (bool great in new[] { false, true })
            for (int seed = 1; seed <= 300; seed++)
            {
                List<RockfallSlot> slots = Fill(seed, 3 + seed % 6, seed % 3 == 0, 1, out _, great);
                foreach (float bend in new[] { -0.52f, -0.25f, 0f, 0.25f, 0.52f })
                {
                    for (float age = 0f; age < 10f; age += 0.19f)
                    {
                        for (int i = 0; i < slots.Count; i++)
                        {
                            for (int k = 0; k < i; k++)
                            {
                                Where(slots[i], age, bend, out float ax, out float az);
                                Where(slots[k], age, bend, out float bx, out float bz);
                                double apart = Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));
                                Assert.Greater(apart, slots[i].Radius + slots[k].Radius, $"seed {seed} great {great} age {age:F1} bend {bend}: {i} and {k}");
                            }
                        }
                    }
                }
            }
        }

        private static void Where(in RockfallSlot s, float age, float bend, out float x, out float z)
        {
            z = s.Z + RockfallFormation.OffsetZ(s.Phase, age);
            x = s.X + RockfallFormation.OffsetX(s.Phase, age) + bend * z;
        }

        [Test]
        public void TheJostle_StaysWithinItsBounds()
        {
            for (float age = 0f; age < 40f; age += 0.03f)
            {
                Assert.LessOrEqual(Math.Abs(RockfallFormation.OffsetX(2f, age)), RockfallFormation.JostleX);
                Assert.LessOrEqual(Math.Abs(RockfallFormation.OffsetZ(2f, age)), RockfallFormation.JostleZ);
            }
        }
    }
}
