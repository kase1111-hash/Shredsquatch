using System;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Where the ghost is drawn: true to its pace, always in sight, and never on top of the rider.</summary>
    [TestFixture]
    public class GhostPlaceTests
    {
        private const double Frame = 1.0 / 60.0;

        // The shapes a screen comes in, from a phone upright to a phone on its side. The view is never
        // narrower than 50 degrees
        private static readonly double[] Aspects = { 9.0 / 19.5, 3.0 / 4.0, 4.0 / 3.0, 16.0 / 9.0, 19.5 / 9.0 };

        internal static GhostView View(double aspect, bool chase, double headingDegrees = 0.0, double over = 0.9)
        {
            double across = Math.Max(Math.Tan(37.5 * Math.PI / 180.0) * aspect, Math.Tan(25.0 * Math.PI / 180.0));
            return new GhostView
            {
                Back = chase ? 4.5 : 0.0,
                TanHalfAcross = across,
                Heading = headingDegrees * Math.PI / 180.0,
                Over = over,
                TanDown = across / aspect
            };
        }

        /// <summary>Over the right shoulder, zoomed in, as while aiming in the chase view.</summary>
        private static GhostView Shoulder(double aspect, double headingDegrees)
        {
            GhostView view = View(aspect, true, headingDegrees);
            view.TanHalfAcross = Math.Max(Math.Tan(29.0 * Math.PI / 180.0) * aspect, Math.Tan(18.0 * Math.PI / 180.0));
            view.TanDown = view.TanHalfAcross / aspect;
            view.Back = 2.2;
            view.Right = 0.7;
            return view;
        }

        [Test]
        public void Squeeze_IsTrueNearby_NeverTurnsBack_AndHasNoKink()
        {
            for (double gap = -50.0; gap <= GhostGap.Near; gap += 0.5) Assert.AreEqual(gap, GhostGap.Squeeze(gap));

            double last = GhostGap.Squeeze(0.0), lastStep = 0.1;
            for (double gap = 0.1; gap < 3000.0; gap += 0.1)
            {
                double now = GhostGap.Squeeze(gap);
                Assert.GreaterOrEqual(now, last);
                Assert.LessOrEqual(now, GhostGap.Far);
                Assert.LessOrEqual(Math.Abs(now - last - lastStep), 0.002, "a kink at " + gap);
                lastStep = now - last;
                last = now;
            }
            Assert.Greater(GhostGap.Squeeze(200.0), 0.95 * GhostGap.Far);
        }

        [Test]
        public void BehindTheRider_ItIsHeldInSight_AndDimmed()
        {
            Assert.AreEqual(GhostGap.Least, GhostGap.Drawn(-400.0));
            Assert.AreEqual(1.0, GhostGap.Solid(0.0));
            Assert.AreEqual(1.0, GhostGap.Solid(60.0));
            Assert.AreEqual(GhostGap.BehindShare, GhostGap.Solid(-30.0), 1e-9);
            Assert.Less(GhostGap.Solid(-3.0), GhostGap.Solid(-1.0));
        }

        [Test]
        public void EveryScreen_EitherView_AnyGap_ShowsIt([Values(true, false)] bool chase)
        {
            foreach (double aspect in Aspects)
            {
                // To both ends of what the board may point across the hill
                for (double heading = -80.0; heading <= 80.0; heading += 10.0)
                {
                    AssertInSight(View(aspect, chase, heading), "aspect " + aspect + ", heading " + heading);
                }
            }
        }

        [Test]
        public void EveryScreen_WhileAiming_AnyGap_ShowsIt()
        {
            foreach (double aspect in Aspects)
            {
                for (double heading = -80.0; heading <= 80.0; heading += 10.0)
                {
                    AssertInSight(Shoulder(aspect, heading), "aiming, aspect " + aspect + ", heading " + heading);
                }
            }
        }

        private static void AssertInSight(GhostView view, string which)
        {
            foreach (double side in new[] { -GhostSide.Beside, GhostSide.Beside, GhostSide.Between, -GhostSide.Between })
            {
                foreach (double gap in new[] { -300.0, -2.0, 0.0, 3.0, 9.0, 15.0, 40.0, 900.0 })
                {
                    GhostPlace.Solve(GhostGap.Drawn(gap), view, side, out double x, out double ahead);
                    string where = which + ", side " + side + ", gap " + gap;
                    Assert.IsTrue(GhostPlace.IsClear(x, ahead), "on top of the rider: " + where);
                    Assert.LessOrEqual(ahead, GhostGap.Far + 0.01, where);
                    Assert.LessOrEqual(Away(x, ahead), GhostPlace.MostAway + 0.01, "carried away: " + where);

                    // From the camera, turned its way: in front of it, and inside the view's sides
                    double sin = Math.Sin(view.Heading), cos = Math.Cos(view.Heading);
                    double dx = x + view.Back * sin - view.Right * cos, dz = ahead + view.Back * cos + view.Right * sin;
                    double depth = dz * cos + dx * sin;
                    double across = dx * cos - dz * sin;
                    Assert.Greater(depth, 0.5, where);
                    Assert.LessOrEqual(Math.Abs(across) / depth, view.TanHalfAcross * 0.9, "out of sight: " + where);
                }
            }
        }

        [Test]
        public void AFarGhost_MovesSmoothly_AsTheViewTurns_AndTheGapGrows()
        {
            // Beyond the oval nothing may jump: a small turn, or a small change of the gap, is a small move
            foreach (double aspect in Aspects)
            {
                for (int back = 0; back < 3; back++)
                {
                    GhostView At(double heading) => back == 2 ? Shoulder(aspect, heading) : View(aspect, back == 1, heading);
                    string which = "aspect " + aspect + ", view " + back;

                    foreach (double gap in new[] { 12.0, 20.0, 40.0, 900.0 })
                    {
                        GhostPlace.Solve(GhostGap.Drawn(gap), At(-85.0), -GhostSide.Beside, out double lastX, out double lastAhead);
                        for (double heading = -85.0; heading <= 85.0; heading += 0.1)
                        {
                            GhostPlace.Solve(GhostGap.Drawn(gap), At(heading), -GhostSide.Beside, out double x, out double ahead);
                            Assert.Less(Away(x - lastX, ahead - lastAhead), 0.15, which + ", gap " + gap + ", heading " + heading);
                            lastX = x;
                            lastAhead = ahead;
                        }
                    }

                    for (double heading = -80.0; heading <= 80.0; heading += 20.0)
                    {
                        GhostView view = At(heading);
                        GhostPlace.Solve(GhostGap.Drawn(12.0), view, -GhostSide.Beside, out double lastX, out double lastAhead);
                        for (double gap = 12.0; gap < 120.0; gap += 0.1)
                        {
                            GhostPlace.Solve(GhostGap.Drawn(gap), view, -GhostSide.Beside, out double x, out double ahead);
                            Assert.Less(Away(x - lastX, ahead - lastAhead), 0.3, which + ", gap " + gap + ", heading " + heading);
                            lastX = x;
                            lastAhead = ahead;
                        }
                    }
                }
            }
        }

        private static double Away(double x, double ahead) => Math.Sqrt(x * x + ahead * ahead);

        [Test]
        public void OnAWideScreen_ItRidesBesideTheRider()
        {
            GhostPlace.Solve(GhostGap.Drawn(0.0), View(16.0 / 9.0, true), -GhostSide.Beside, out double x, out double ahead);
            Assert.AreEqual(-GhostSide.Beside, x, 0.01);
            Assert.AreEqual(GhostGap.Least, ahead, 0.01);
        }

        [Test]
        public void NeverOnTopOfTheRider_WhateverTheRiderDoes()
        {
            var random = new Random(11);
            foreach (double aspect in Aspects)
            {
                var place = new GhostPlace();
                var side = new GhostSide();
                double gap = 0.0, gapSpeed = 0.0, heading = 0.0, riderX = 0.0, steer = 0.0, over = 0.9;
                bool chase = true, left = true, right = true;
                double lastX = 0.0, lastAhead = 0.0;
                for (int i = 0; i < 60 * 240; i++)
                {
                    if (i % 90 == 0)
                    {
                        gapSpeed = (random.NextDouble() - 0.5) * 24.0;
                        steer = (random.NextDouble() - 0.5) * 160.0;
                        left = random.NextDouble() < 0.7;
                        right = random.NextDouble() < 0.7;
                        over = random.NextDouble() < 0.2 ? 6.0 : 0.9;
                    }
                    if (i % 900 == 0) chase = !chase;
                    gap = Math.Max(-60.0, Math.Min(200.0, gap + gapSpeed * Frame));
                    heading += (steer - heading) * 5.0 * Frame;
                    riderX += Math.Sin(heading * Math.PI / 180.0) * 25.0 * Frame;

                    side.Step(left, right, Frame);
                    place.Step(gap, View(aspect, chase, heading, over), side.Across, riderX, 20.0, Frame);
                    Assert.IsTrue(GhostPlace.IsClear(place.Across, place.Ahead), "frame " + i + ", aspect " + aspect);
                    Assert.LessOrEqual(place.Ahead, GhostGap.Far + GhostPlace.MostExtra + 1.0);

                    // It moves about the rider, it does not jump about them
                    if (i > 0)
                    {
                        double moved = Math.Sqrt((place.Across - lastX) * (place.Across - lastX) + (place.Ahead - lastAhead) * (place.Ahead - lastAhead));
                        Assert.LessOrEqual(moved, 0.9, "frame " + i + ", aspect " + aspect);
                    }
                    lastX = place.Across;
                    lastAhead = place.Ahead;
                }
            }
        }

        [Test]
        public void AtASteadyGap_ItKeepsThePaceExactly()
        {
            var place = new GhostPlace();
            GhostView view = View(16.0 / 9.0, true);
            for (int i = 0; i < 600; i++)
            {
                double gap = 2.0 + 0.01 * i;
                place.Step(gap, view, -GhostSide.Beside, 0.0, 20.0, Frame);
                Assert.AreEqual(gap, place.Ahead, 0.05);
                Assert.AreEqual(-GhostSide.Beside, place.Across, 0.3);
            }
        }

        [Test]
        public void HighOverTheSnow_ItIsDrawnFurtherOn_ToBeSeen()
        {
            GhostPlace.Solve(2.0, View(16.0 / 9.0, true, 0.0, 9.0), -GhostSide.Beside, out _, out double ahead);
            Assert.Greater(ahead, 5.0);
            GhostPlace.Solve(2.0, View(16.0 / 9.0, true, 0.0, 400.0), -GhostSide.Beside, out _, out ahead);
            Assert.LessOrEqual(ahead, 2.0 + GhostPlace.MostExtra + 1e-6);
        }

        [Test]
        public void Side_ChangesOnlyForGoodReason()
        {
            var side = new GhostSide();
            Assert.AreEqual(-1, side.Side);
            for (int i = 0; i < 18; i++) side.Step(false, true, Frame);
            Assert.AreEqual(-1, side.Side, "a tree going by is no reason");
            for (int i = 0; i < 12; i++) side.Step(false, true, Frame);
            Assert.AreEqual(1, side.Side);

            // The other side turns bad at once: it does not dart back
            for (int i = 0; i < 100; i++) side.Step(true, false, Frame);
            Assert.AreEqual(1, side.Side);
            for (int i = 0; i < 100; i++) side.Step(true, false, Frame);
            Assert.AreEqual(-1, side.Side);

            // Both bad: between them, and back out when there is room
            for (int i = 0; i < 240; i++) side.Step(false, false, Frame);
            Assert.IsTrue(side.IsBetween);
            Assert.AreEqual(GhostSide.Between, Math.Abs(side.Across));
            for (int i = 0; i < 240; i++) side.Step(false, true, Frame);
            Assert.IsFalse(side.IsBetween);
            Assert.AreEqual(GhostSide.Beside, side.Across);
        }
    }
}
