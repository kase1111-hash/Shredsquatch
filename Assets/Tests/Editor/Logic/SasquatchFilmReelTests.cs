using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Film;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the closing film is shot, and from where it is seen.</summary>
    [TestFixture]
    public class SasquatchFilmReelTests
    {
        private const int Seed = 42;

        [Test]
        public void Reels_AreClearFromEndToEnd_ByEveryLayout_AndThereAreAlwaysThree()
        {
            var settings = new TerrainFeatureSettings();
            var ground = new SasquatchFilmGround(Seed, settings);
            var scout = new SasquatchFilmScout(Seed, ground);
            var spots = new HashSet<int>();
            var places = new HashSet<SasquatchFilmPlace>();
            SasquatchFilmPlace last = (SasquatchFilmPlace)(-1);
            int lights = 0;
            for (int n = 0; n < 60; n++)
            {
                bool night = n % 6 >= 4;
                for (int i = 0; i < 100000 && !scout.IsReady; i++) scout.Step(8, night);
                Assert.IsTrue(scout.IsReady, "reel " + n);
                SasquatchFilmReel reel = scout.Take();
                Assert.AreNotEqual(last, reel.Place);
                last = reel.Place;
                Assert.That(reel.Length, Is.InRange(SasquatchFilmScout.Shortest, SasquatchFilmScout.Longest + 0.001));
                if (reel.Place == SasquatchFilmPlace.LightShow)
                {
                    Assert.IsTrue(night, "the lights are for the dark");
                    lights++;
                }
                if (spots.Add(reel.Spot)) CheckClear(settings, reel);
                places.Add(reel.Place);
            }
            Assert.GreaterOrEqual(places.Count, 3);
            Assert.GreaterOrEqual(scout.Alive, 3);
            Assert.GreaterOrEqual(lights, scout.Alive > 0 && places.Contains(SasquatchFilmPlace.LightShow) ? 5 : 0);
        }

        // Finer than the scout looks, and past both ends: nothing there that a rider could meet
        private static void CheckClear(TerrainFeatureSettings s, SasquatchFilmReel reel)
        {
            var trees = new List<TreeLineTree>();
            for (double z = reel.StartZ - 8; z <= reel.EndZ + 24; z += 1.5)
            {
                double x = reel.LineX(Seed, z);
                double wide = SasquatchFilmGround.HalfWidth + (reel.Place == SasquatchFilmPlace.LightShow ? 0 : 1);
                for (double u = -wide; u <= wide; u += 1)
                {
                    string where = reel.Place + " x " + (x + u) + " z " + z;
                    Assert.IsFalse(StructureLayout.Blocks(Seed, s, x + u, z), where);
                    Assert.IsFalse(SectionLayouts.Blocks(Seed, s, x + u, z), where);
                    Assert.IsFalse(SectionLayouts.BlocksRider(Seed, s, x + u, z), where);
                    Assert.IsFalse(CragLayout.BlocksWithGap(Seed, s, x + u, z, 0.5), where);
                    Assert.IsFalse(AFrameLayout.Blocks(Seed, s, x + u, z, 0.5), where);
                    Assert.IsFalse(SnowBeltLayout.Blocks(Seed, s, x + u, z, 0.5), where);
                    Assert.IsFalse(LiftLayout.IsReserved(Seed, s, x + u, z), where);
                    Assert.IsFalse(RailLineLayout.IsReserved(Seed, s, x + u, z), where);
                    Assert.IsFalse(SlalomLayout.IsReserved(Seed, s, x + u, z), where);
                    Assert.IsFalse(GlacierLayout.NearCrevasse(Seed, s, x + u, z, 2), where);
                    CourseSection section = CourseMap.SectionAt(z);
                    Assert.AreNotEqual(CourseSection.Town, section, "traffic");
                    if (section == CourseSection.Lake) Assert.IsFalse(LakeLayout.ThinAt(Seed, x + u, z), where);
                    if (section == CourseSection.TreeLine) Assert.Greater(CourseMap.NearestTree(Seed, x + u, z, 3, trees), 2, where);
                }
            }
        }

        [Test]
        public void Scout_NeverGoesBackToADroppedSpot_AndAlwaysHasSomethingToShow()
        {
            var scout = new SasquatchFilmScout(Seed, new SasquatchFilmGround(Seed, new TerrainFeatureSettings()));
            var dropped = new HashSet<int>();
            for (int n = 0; n < SasquatchFilmSpots.Count + 4; n++)
            {
                for (int i = 0; i < 100000 && !scout.IsReady; i++) scout.Step(8, false);
                Assert.IsTrue(scout.IsReady);
                SasquatchFilmReel reel = scout.Take();
                Assert.Greater(reel.Length, 0);

                // Everything is built over in the end: then the last one, again and again
                if (scout.Alive > 0) Assert.IsTrue(dropped.Add(reel.Spot), "spot " + reel.Spot);
                scout.Drop(reel.Spot);
            }
            Assert.AreEqual(0, scout.Alive);
        }

        // Down the middle of the packed snow wherever there is a drive, in every lane, and never with a jolt
        [Test]
        public void ReelsAmongTheLights_KeepToTheDrive_AndThereAreNoneWithoutOne()
        {
            var ground = new SasquatchFilmGround(Seed, new TerrainFeatureSettings());
            for (int spot = 0; spot < SasquatchFilmSpots.Count; spot++)
            {
                if (SasquatchFilmSpots.PlaceOf(spot) != SasquatchFilmPlace.LightShow) continue;
                for (int n = 0; n < SasquatchFilmSpots.LinesOf(spot); n++)
                {
                    SasquatchFilmReel reel = SasquatchFilmSpots.Line(spot, n, 0);
                    Assert.AreEqual(0, reel.X % LightShowLayout.LanePitch, 1e-9);
                    double last = double.NaN;
                    for (double z = reel.StartZ; z < reel.EndZ; z += 2)
                    {
                        double x = reel.LineX(Seed, z);
                        if (LightShowLayout.Packed(Seed, x, z) < 0.9)
                        {
                            Assert.IsFalse(ground.RowClear(reel, z), "no drive at " + z);
                            last = double.NaN;
                            continue;
                        }
                        Assert.AreEqual(LightShowLayout.Packed(Seed, x - 6, z), LightShowLayout.Packed(Seed, x + 6, z), 0.1, "the middle at " + z);
                        if (!double.IsNaN(last)) Assert.Less(Math.Abs(x - last), 1.2, "a jolt at " + z);
                        last = x;
                    }
                }
            }
        }

        [Test]
        public void Camera_TurnsAllRound_AndStopsWhereItMust()
        {
            var camera = new SasquatchFilmCamera(Seed);
            camera.NewReel();
            for (int i = 0; i < 400; i++)
            {
                camera.Turn(25, i % 2 == 0 ? 40 : -90);
                camera.Zoom(i % 3 == 0 ? 3 : -4);
                camera.Step(1.0 / 60);
                Assert.That(camera.Pitch, Is.InRange(SasquatchFilmCamera.LowestPitch, SasquatchFilmCamera.HighestPitch));
                Assert.That(camera.Distance, Is.InRange(SasquatchFilmCamera.Nearest, SasquatchFilmCamera.Farthest));
                Assert.Less(Math.Abs(camera.Yaw), 800);
            }

            camera.SwapView();
            Assert.IsTrue(camera.FirstPerson);
            for (int i = 0; i < 60; i++)
            {
                camera.Turn(30, 30);
                camera.Step(1.0 / 60);
            }
            Assert.AreEqual(1, camera.Glide, 1e-9);
            Assert.AreEqual(SasquatchFilmCamera.EyeYaw, camera.LookYaw, 0.5);
            Assert.AreEqual(-SasquatchFilmCamera.EyePitch, camera.LookPitch, 0.5);
            camera.SwapView();
            for (int i = 0; i < 60; i++) camera.Step(1.0 / 60);
            Assert.AreEqual(0, camera.Glide, 1e-9);
        }

        [Test]
        public void Camera_DriftsAlone_AndKeepsStillUnderAHand()
        {
            var camera = new SasquatchFilmCamera(Seed);
            camera.NewReel();
            double from = camera.Yaw;
            for (int i = 0; i < 600; i++) camera.Step(1.0 / 60);
            Assert.Greater(Math.Abs(camera.Yaw - from), 20);

            camera.Turn(10, 0);
            for (int i = 0; i < 120; i++) camera.Step(1.0 / 60);
            double held = camera.Yaw;
            for (int i = 0; i < 600; i++) camera.Step(1.0 / 60);
            Assert.AreEqual(held, camera.Yaw, 0.01);

            // Nor does a cut take it out of the hand
            camera.NewReel();
            Assert.AreEqual(held, camera.Yaw, 0.01);
        }

        [Test]
        public void Cut_ClosesHoldsAndOpens()
        {
            var cut = new SasquatchFilmCut();
            Assert.IsFalse(cut.IsBusy);
            cut.Close();
            double last = 0;
            for (int i = 0; i < 40; i++)
            {
                cut.Step(1.0 / 60);
                Assert.GreaterOrEqual(cut.Alpha, last);
                last = cut.Alpha;
            }
            Assert.IsTrue(cut.IsHeld);
            double held = cut.HeldFor;
            cut.Step(9);
            Assert.IsTrue(cut.IsHeld);
            Assert.AreEqual(held + 9, cut.HeldFor, 1e-9);
            cut.Open();
            Assert.AreEqual(0, cut.HeldFor);
            Assert.AreEqual(1, cut.Alpha);
            for (int i = 0; i < 40; i++) cut.Step(1.0 / 60);
            Assert.AreEqual(0, cut.Alpha);
            Assert.IsFalse(cut.IsBusy);
        }

        [Test]
        public void Clock_RunsThroughTheWholeDay_WithoutAJumpInTheSky()
        {
            var clock = new SasquatchFilmClock();
            var phases = new HashSet<TimeOfDay>();
            SkyState was = SkyModel.Evaluate((float)clock.Km, true);
            bool dark = false;
            for (int i = 0; i < 3 * 60 * 60 * 4; i++)
            {
                clock.Step(0.25);
                phases.Add(clock.Phase);
                SkyState now = SkyModel.Evaluate((float)clock.Km, true);
                Assert.AreEqual(was.Night, now.Night, 0.02);
                Assert.AreEqual(was.Visibility, now.Visibility, 3);
                was = now;
                if (clock.DarkIn(0)) Assert.AreEqual(TimeOfDay.Night, clock.Phase);
                dark |= clock.DarkIn(0);
                Assert.Less(clock.Km, 2 * DayCycle.DayKm + 0.01);
            }
            Assert.AreEqual(4, phases.Count);
            Assert.IsTrue(dark);
        }
    }
}
