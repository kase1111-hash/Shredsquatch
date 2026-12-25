using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The game corner of an Alpine Lodge: a mat a rider can stop on and nothing stands on, a board on a clear piece of
    /// wall, a table along the other one, and the way straight through left open.
    /// </summary>
    [TestFixture]
    public class LodgeGamePlaceTests
    {
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private static IEnumerable<LodgePlan> Lodges()
        {
            foreach (int seed in new[] { 1, 42, -7, 9001 })
            {
                for (int cycle = 0; cycle < 5; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++) yield return new LodgePlan(seed, cycle, lane);
                }
            }
        }

        [Test]
        public void TheMat_IsInTheRidersOwnLane_AndFoundFromFarOff()
        {
            foreach (int seed in new[] { 1, 42, -7 })
            {
                for (int cycle = 0; cycle < 4; cycle++)
                {
                    double start = CourseMap.SectionStart(CourseSection.Lodge, cycle);
                    foreach (float x in new[] { 0f, (float)CourseMap.LodgeLanePitch, -(float)CourseMap.LodgeLanePitch })
                    {
                        Assert.IsTrue(LodgeGamePlace.TryNext(seed, Settings, x, start - 100, 420, out MiniGamePlace place));
                        Assert.AreEqual(cycle, place.Cycle);
                        Assert.AreEqual((int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch), place.Lane);
                        Assert.Less(Math.Abs(place.MatFromX - x), 20f);
                        Assert.IsFalse(LodgeGamePlace.TryNext(seed, Settings, x, start - 900, 420, out _), "too far off");
                        Assert.IsFalse(LodgeGamePlace.TryNext(seed, Settings, x, place.MatToZ + 1, 420, out _), "past it");
                    }
                }
            }
            Assert.IsFalse(LodgeGamePlace.TryNext(42, new TerrainFeatureSettings { Sections = false }, 0f, 20000, 1e6, out _));
            Assert.IsFalse(LodgeGamePlace.TryNext(42, null, 0f, 20000, 1e6, out _));
        }

        [Test]
        public void EveryGame_SharesTheMat_AndHasAPlaceOfItsOwn()
        {
            foreach (LodgePlan plan in Lodges())
            {
                MiniGamePlace darts = At(plan, MiniGameKind.Darts);
                foreach (MiniGameKind kind in LodgeGamePlace.Kinds)
                {
                    MiniGamePlace place = At(plan, kind);
                    Assert.AreEqual(darts.MatFromX, place.MatFromX);
                    Assert.AreEqual(darts.MatToZ, place.MatToZ);
                    Assert.AreEqual(1, Math.Abs(place.Side));
                    Assert.Less(place.MatFromX, place.MatToX);
                    Assert.Less(place.MatFromZ, place.MatToZ);
                    if (kind == MiniGameKind.Darts) continue;
                    Assert.Greater(Math.Abs(place.X - darts.X) + Math.Abs(place.Z - darts.Z), 8);
                }
            }
        }

        [Test]
        public void TheBoard_HangsOnTheWall_AndTheThrowerFacesIt()
        {
            foreach (LodgePlan plan in Lodges())
            {
                MiniGamePlace darts = At(plan, MiniGameKind.Darts);
                double yaw = darts.Yaw * Math.PI / 180, wall = darts.X + Math.Sin(yaw) * DartsBoard.Distance;
                Assert.AreEqual(LodgePlan.HallHalf, Math.Abs(wall - plan.CentreX), 0.02);
                Assert.AreEqual(0, Math.Cos(yaw), 1e-6);

                // On the wall the mat is nearest to
                Assert.AreEqual(Math.Sign(wall - plan.CentreX), Math.Sign(0.5 * (darts.MatFromX + darts.MatToX) - plan.CentreX));
            }
        }

        [Test]
        public void NothingStandsOnTheMat_NorBeforeTheBoard()
        {
            foreach (LodgePlan plan in Lodges())
            {
                MiniGamePlace place = At(plan, MiniGameKind.Darts);
                double x0 = place.MatFromX - plan.CentreX, x1 = place.MatToX - plan.CentreX, v0 = place.MatFromZ - plan.StartZ, v1 = place.MatToZ - plan.StartZ;
                double oche = place.X - plan.CentreX, board = Math.Sign(oche) * (LodgePlan.HallHalf - 0.05), v = place.Z - plan.StartZ;
                Assert.IsTrue(plan.Solids.Exists(s => s.Kind == LodgeSolidKind.GameTable), "the long table is there to be bumped into");
                foreach (LodgeSolid solid in plan.Solids)
                {
                    if (solid.Overhead && solid.Under0 > LodgeFloor.Height(solid.V0) + 2.5) continue;
                    string at = $"{solid.Kind}, seed {plan.Seed}, cycle {plan.Cycle}, lane {plan.Lane}";
                    Assert.IsFalse(solid.X0 < x1 && solid.X1 > x0 && solid.V0 < v1 && solid.V1 > v0, at + " on the mat");
                    Assert.IsFalse(solid.X0 < Math.Max(oche, board) && solid.X1 > Math.Min(oche, board) && solid.V0 < v + 0.8 && solid.V1 > v - 0.8, at + " before the board");
                }
            }
        }

        [Test]
        public void TheWayStraightThrough_StaysOpen()
        {
            // Beside the rug, and between it and the table, there is room for the fastest line through the hall
            Assert.Less(LodgeGamePlace.RugX1 + LodgeGamePlace.RugInner, 0);
            Assert.Greater(LodgePlan.TableInner - LodgeGamePlace.RugX1, 9);
            Assert.Greater(LodgeGamePlace.RugX0 - LodgeGamePlace.RugOuter, -LodgePlan.HallHalf + LodgeGamePlace.OcheDistance, "the thrower does not stand on it");
            Assert.IsTrue(LodgeGamePlace.InTheWay(-3, 136));
            Assert.IsTrue(LodgeGamePlace.InTheWay(-9, LodgeGamePlace.BoardV));
            Assert.IsFalse(LodgeGamePlace.InTheWay(3, 136));
        }

        [Test]
        public void ItIsSaid_InTimeToBrake()
        {
            foreach (int side in new[] { -1, 0, 1 })
            {
                foreach (bool lake in new[] { false, true })
                {
                    foreach (string line in new[] { MiniGameText.ComingUp(lake, side), MiniGameText.SlowDown(lake, side) })
                    {
                        string[] halves = line.Split('\n');
                        Assert.AreEqual(2, halves.Length);
                        // The prompt's two lines of 840 at 28
                        foreach (string half in halves) Assert.LessOrEqual(half.Length * 28 * 0.62f, 840f, half);
                    }
                }
            }
            StringAssert.Contains("LEFT", MiniGameText.ComingUp(false, -1));
            StringAssert.Contains("RIGHT", MiniGameText.SlowDown(true, 1));
            Assert.Greater(LodgeGamePlace.RugV0 - LodgeGamePlace.SecondWordV, 45);
        }

        #region The camera

        [Test]
        public void TheCardsPicture_LooksIntoTheRoom()
        {
            foreach (MiniGameKind kind in new[] { MiniGameKind.Darts, MiniGameKind.Marshmallow, MiniGameKind.Shuffleboard, MiniGameKind.IceFishing })
            foreach (int side in new[] { -1, 1 })
            foreach (bool tall in new[] { false, true })
            {
                MiniGameStage.Card(kind, side, tall, out Vec3 eye, out Vec3 look, out float fieldOfView);
                Assert.That(eye.Y, Is.InRange(1.4f, 3f), "at a person's height");
                Assert.Greater(look.Z, eye.Z);
                Assert.That(fieldOfView, Is.InRange(30f, 75f));
            }
        }

        [Test]
        public void TheCamera_GlidesThere_AtAnyFrameRate()
        {
            Vec3 a = new Vec3(0f, 1f, 0f), b = new Vec3(2f, 2f, -3f), look = new Vec3(0f, 1f, 5f);
            var quick = new MiniGameStage();
            var slow = new MiniGameStage();
            quick.From(a, look, 60f);
            slow.From(a, look, 60f);
            for (int i = 0; i < 30; i++) quick.Glide(b, look, 30f, 0.01f, false);
            for (int i = 0; i < 3; i++) slow.Glide(b, look, 30f, 0.1f, false);
            Assert.Less((quick.Eye - slow.Eye).Length, 0.02f);
            Assert.Less((quick.Eye - b).Length, 1.2f);
            for (int i = 0; i < 100; i++) quick.Glide(b, look, 30f, 0.1f, false);
            Assert.Less((quick.Eye - b).Length, 1e-3f);
            Assert.AreEqual(30f, quick.FieldOfView, 0.01f);

            Vec3 before = quick.Eye;
            quick.Glide(a, look, 60f, 0f, false);
            Assert.AreEqual(before.X, quick.Eye.X, "a question holds the picture still");
        }

        #endregion

        private static MiniGamePlace At(LodgePlan plan, MiniGameKind kind)
        {
            return LodgeGamePlace.At(plan.Seed, plan.Cycle, plan.Lane, kind);
        }
    }
}
