using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What the rest of the mountain relies on from LightShowLayout and ResortLayout, whatever they build: where they
    /// are, that the signs and the gondolas' top stations keep their open snow, and that nobody is put into anything.
    /// </summary>
    [TestFixture]
    public class NewSectionLayoutsTests
    {
        private static readonly int[] Seeds = { 1, 42, 2026 };
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        [Test]
        public void TheLightShow_KnowsItsPlaces()
        {
            double start = CourseMap.SectionStart(CourseSection.LightShow, 3);
            Assert.IsFalse(LightShowLayout.TryGetPlace(0, start - 0.01, out _, out _, out _, out _));
            Assert.IsTrue(LightShowLayout.TryGetPlace(300, start, out int cycle, out int lane, out double u, out double v));
            Assert.AreEqual(3, cycle);
            Assert.AreEqual(1, lane);
            Assert.AreEqual(300 - LightShowLayout.LanePitch, u, 1e-9);
            Assert.AreEqual(0, v, 1e-6);
            Assert.IsTrue(LightShowLayout.TryGetPlace(-128, start + CourseMap.LightShowLength - 0.01, out _, out lane, out u, out _));
            Assert.AreEqual(0, lane, "the line between two lanes belongs to the one on its right");
            Assert.AreEqual(-128, u);
            Assert.IsFalse(LightShowLayout.TryGetPlace(0, start + CourseMap.LightShowLength, out _, out _, out _, out _));
            foreach (double bad in new[] { double.NaN, double.NegativeInfinity, 0.0, 5000.0 }) Assert.IsFalse(LightShowLayout.TryGetPlace(0, bad, out _, out _, out _, out _), bad.ToString());
        }

        [Test]
        public void TheResort_KnowsItsPlaces()
        {
            double start = CourseMap.SectionStart(CourseSection.Resort, 3);
            Assert.IsFalse(ResortLayout.TryGetPlace(start - 0.01, out _, out _));
            Assert.IsTrue(ResortLayout.TryGetPlace(start + 700, out int cycle, out double v));
            Assert.AreEqual(3, cycle);
            Assert.AreEqual(700, v, 1e-6);
            Assert.IsFalse(ResortLayout.TryGetPlace(start + CourseMap.ResortLength, out _, out _));
            foreach (double bad in new[] { double.NaN, double.NegativeInfinity, 0.0, 5000.0 }) Assert.IsFalse(ResortLayout.TryGetPlace(bad, out _, out _), bad.ToString());
        }

        [Test]
        public void Reaches_AgreesWithTheCourse_ChunkByChunk()
        {
            for (int row = 0; row < 200; row++)
            {
                double minZ = row * 256.0 - 128, maxZ = minZ + 256;
                bool show = false, resort = false;
                for (double z = minZ; z < maxZ; z += 1)
                {
                    CourseSection section = CourseMap.SectionAt(z);
                    show |= section == CourseSection.LightShow;
                    resort |= section == CourseSection.Resort;
                }
                Assert.AreEqual(show, LightShowLayout.Reaches(minZ, maxZ), "row " + row);
                Assert.AreEqual(resort, ResortLayout.Reaches(minZ, maxZ), "row " + row);
            }
        }

        [Test]
        public void ParkLines_KeepOffBoth_AndSwitchedOffNeitherIsThere()
        {
            var off = new TerrainFeatureSettings { Sections = false };
            foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
            {
                double start = CourseMap.SectionStart(section, 0), end = CourseMap.SectionEnd(section, 0);
                for (double z = start; z < end; z += 24)
                {
                    for (double x = -400; x <= 400; x += 100)
                    {
                        Assert.IsTrue(TerrainFeatures.BlocksPark(42, Settings, x, z), $"{section} ({x}, {z - start})");
                        Assert.IsFalse(SectionLayouts.BlocksPark(42, off, x, z));
                        Assert.IsFalse(SectionLayouts.IsReserved(42, off, x, z));
                        Assert.IsFalse(SectionLayouts.Blocks(42, off, x, z));
                        Assert.IsFalse(SectionLayouts.BlocksRider(42, off, x, z));
                    }
                }
            }
        }

        [Test]
        public void TheSigns_AndTheGondolasTopStations_KeepTheirOpenSnow()
        {
            foreach (int seed in Seeds)
            {
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    double show = CourseMap.SectionEnd(CourseSection.LightShow, cycle), resort = CourseMap.SectionStart(CourseSection.Resort, cycle), moguls = CourseMap.SectionEnd(CourseSection.Resort, cycle);
                    foreach (var (from, to) in new[] { (show - LightShowLayout.SignRoom, show), (resort, resort + ResortLayout.SignRoom), (moguls - ResortLayout.LiftRoom, moguls) })
                    {
                        for (double z = from; z < to; z += 4)
                        {
                            for (double x = -512; x <= 512; x += 8)
                            {
                                string at = $"seed {seed} cycle {cycle} ({x}, {z})";
                                Assert.IsFalse(SectionLayouts.IsReserved(seed, Settings, x, z), at);
                                Assert.IsFalse(SectionLayouts.Blocks(seed, Settings, x, z), at);
                                Assert.IsFalse(SectionLayouts.BlocksRider(seed, Settings, x, z), at);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void ARider_IsStoodUp_OnOpenSnow()
        {
            foreach (int seed in Seeds)
            {
                foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
                {
                    double start = CourseMap.SectionStart(section, 1), end = CourseMap.SectionEnd(section, 1);
                    for (double z = start; z < end; z += 8)
                    {
                        for (double x = -500; x <= 500; x += 20)
                        {
                            double open = section == CourseSection.LightShow ? LightShowLayout.NearestOpenX(seed, x, z) : ResortLayout.NearestOpenX(seed, x, z);
                            Assert.IsFalse(SectionLayouts.BlocksRider(seed, Settings, open, z), $"{section} seed {seed} ({x} to {open}, {z - start})");
                            Assert.LessOrEqual(Math.Abs(open - x), 130, $"{section} seed {seed}: not far off");
                        }
                    }
                }
            }
        }

        [Test]
        public void WhatTheyLay_StandsInTheRectangle_AndEveryChunkHasItsOwn()
        {
            var coins = new List<TerrainFeatures.TrailCoin>();
            var people = new List<PersonSpot>();
            var rails = new List<RailLineSpec>();
            foreach (int seed in Seeds)
            {
                foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
                {
                    int inChunks = 0;
                    for (int row = CourseRows.First(section); row <= CourseRows.Last(section); row++)
                    {
                        for (int column = -2; column <= 2; column++)
                        {
                            double minX = column * 256.0 - 128, minZ = row * 256.0 - 128;
                            Lay(section, seed, minX, minZ, minX + 256, minZ + 256, coins, people, rails);
                            inChunks += coins.Count + people.Count + rails.Count;
                            foreach (TerrainFeatures.TrailCoin coin in coins)
                            {
                                Assert.IsTrue(coin.X >= minX && coin.X < minX + 256 && coin.Z >= minZ && coin.Z < minZ + 256);
                                Assert.IsTrue(TerrainFeatures.LaysOwnCoins(CourseMap.SectionAt(coin.Z)), "a coin outside the section would be laid on reserved ground");
                            }
                        }
                    }
                    double top = CourseRows.First(section) * 256.0 - 128, bottom = CourseRows.Last(section) * 256.0 + 128;
                    Lay(section, seed, -640, top, 640, bottom, coins, people, rails);
                    Assert.AreEqual(coins.Count + people.Count + rails.Count, inChunks, $"{section} seed {seed}");
                }
            }
        }

        private static void Lay(CourseSection section, int seed, double minX, double minZ, double maxX, double maxZ,
            List<TerrainFeatures.TrailCoin> coins, List<PersonSpot> people, List<RailLineSpec> rails)
        {
            coins.Clear();
            people.Clear();
            rails.Clear();
            if (section == CourseSection.LightShow)
            {
                LightShowLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, coins);
                LightShowLayout.PeopleInRect(seed, minX, minZ, maxX, maxZ, false, people);
                LightShowLayout.RailLines(seed, Settings, minX, minZ, maxX, maxZ, rails);
                return;
            }
            ResortLayout.CoinsInRect(seed, minX, minZ, maxX, maxZ, coins);
            ResortLayout.PeopleInRect(seed, minX, minZ, maxX, maxZ, false, people);
            ResortLayout.RailLines(seed, Settings, minX, minZ, maxX, maxZ, rails);
        }

        [Test]
        public void TheWayRound_IsTheWayThere_WhereNothingStandsOnIt()
        {
            foreach (int seed in Seeds)
            {
                foreach (CourseSection section in new[] { CourseSection.LightShow, CourseSection.Resort })
                {
                    double start = CourseMap.SectionStart(section, 0), length = CourseMap.SectionEnd(section, 0) - start;
                    for (double v = 0; v < length - 30; v += 10)
                    {
                        for (double x = -200; x <= 200; x += 25)
                        {
                            bool round = section == CourseSection.LightShow
                                ? LightShowLayout.TryWayRound(seed, Settings, x, start + v, x + 5, start + v + 30, out double wayX, out double wayZ)
                                : ResortLayout.TryWayRound(seed, Settings, x, start + v, x + 5, start + v + 30, out wayX, out wayZ);
                            if (round) continue;
                            Assert.AreEqual(x + 5, wayX);
                            Assert.AreEqual(start + v + 30, wayZ);
                        }
                    }
                }
            }
        }

        [Test]
        public void OnlyTheSections_ThatLayTheirOwn_KeepCoinsOnReservedGround()
        {
            foreach (CourseSection section in (CourseSection[])Enum.GetValues(typeof(CourseSection)))
            {
                bool own = section == CourseSection.Lake || section == CourseSection.LightShow || section == CourseSection.Resort
                    || section == CourseSection.IceRiver;
                Assert.AreEqual(own, TerrainFeatures.LaysOwnCoins(section), section.ToString());
            }
        }

        [Test]
        public void TheGroundOfBoth_IsZeroAtTheirEnds()
        {
            // The snow never steps where two sections meet
            for (double x = -500; x <= 500; x += 7)
            {
                foreach (int seed in Seeds)
                {
                    Assert.AreEqual(0.0, CourseMap.LightShowHeight(seed, 1, x, 0), 1e-9);
                    Assert.AreEqual(0.0, CourseMap.LightShowHeight(seed, 1, x, CourseMap.LightShowLength), 1e-9);
                    Assert.AreEqual(0.0, CourseMap.ResortHeight(seed, 1, x, 0), 1e-9);
                    Assert.AreEqual(0.0, CourseMap.ResortHeight(seed, 1, x, CourseMap.ResortLength), 1e-9);
                }
            }
        }
    }
}
