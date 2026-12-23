using System;
using NUnit.Framework;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where the ghost is drawn: ahead or behind by exactly its true gap, in sight across the slope, and
    /// never on top of the rider.
    /// </summary>
    [TestFixture]
    public class GhostPlaceTests
    {
        private const double Frame = 1.0 / 60.0;

        // The shapes a screen comes in, from a phone upright to a phone on its side. The view is never
        // narrower than 50 degrees
        private static readonly double[] Aspects = { 9.0 / 19.5, 3.0 / 4.0, 4.0 / 3.0, 16.0 / 9.0, 19.5 / 9.0 };

        private static GhostView View(double aspect, bool chase, double headingDegrees = 0.0)
        {
            return new GhostView
            {
                Back = chase ? 4.5 : 0.0,
                TanHalfAcross = Math.Max(Math.Tan(37.5 * Math.PI / 180.0) * aspect, Math.Tan(25.0 * Math.PI / 180.0)),
                Heading = headingDegrees * Math.PI / 180.0
            };
        }

        /// <summary>Over the right shoulder, zoomed in, as while aiming in the chase view.</summary>
        private static GhostView Shoulder(double aspect, double headingDegrees)
        {
            GhostView view = View(aspect, true, headingDegrees);
            view.TanHalfAcross = Math.Max(Math.Tan(29.0 * Math.PI / 180.0) * aspect, Math.Tan(18.0 * Math.PI / 180.0));
            view.Back = 2.2;
            view.Right = 0.7;
            return view;
        }

        [Test]
        public void ItIsDrawnAtItsTrueGap()
        {
            for (double gap = -400.0; gap <= GhostGap.MostDrawn; gap += 0.5) Assert.AreEqual(gap, GhostGap.Drawn(gap));
            Assert.AreEqual(GhostGap.MostDrawn, GhostGap.Drawn(5000.0), "on the horizon, short of where the view ends");
            Assert.Less(GhostGap.MostDrawn, 1000.0);
        }

        [Test]
        public void Figure_IsAllThere_FromBehindTheRiderToFarAhead()
        {
            Assert.AreEqual(1.0, GhostGap.Solid(0.0), "level it is as solid as ever");
            for (double gap = -35.0; gap <= 250.0; gap += 1.0) Assert.AreEqual(1.0, GhostGap.Solid(gap), "at " + gap);

            // It goes where it is not drawn any more, without a jump
            double last = 0.0;
            for (double gap = GhostGap.LeavesAt; gap <= GhostGap.FigureEnds; gap += 0.1)
            {
                double now = GhostGap.Solid(gap);
                Assert.Less(Math.Abs(now - last), 0.01, "at " + gap);
                last = now;
            }
            Assert.IsFalse(GhostGap.ShowsFigure(GhostGap.LeavesAt));
            Assert.IsFalse(GhostGap.ShowsFigure(GhostGap.FigureEnds));
            Assert.AreEqual(0.0, GhostGap.Solid(GhostGap.LeavesAt));
            Assert.AreEqual(0.0, GhostGap.Solid(GhostGap.FigureEnds), 1e-9);
        }

        [Test]
        public void FurtherOff_ItAlwaysLooksSmaller_AndNeverGoesOutOfSight()
        {
            const double Pixels = 704.0;    // of a 1080 line screen, for each metre a metre off
            double lastFigure = double.MaxValue, lastBeacon = double.MaxValue;
            for (double gap = 5.0; gap <= 5000.0; gap += 1.0)
            {
                double away = GhostGap.Drawn(gap) + 4.5;
                double figure = 1.8 * GhostGap.Scale(gap) * Pixels / away;
                double beacon = GhostGap.BeaconHeight(gap) * Pixels / away;
                Assert.Greater(GhostGap.BeaconLift(gap), 2.0 * GhostGap.Scale(gap), "clear of its head");
                double wide = GhostGap.BeaconWidth(gap) * Pixels / away;
                if (GhostGap.ShowsFigure(gap))
                {
                    Assert.LessOrEqual(figure, lastFigure + 0.1, "the figure, at " + gap);
                    lastFigure = figure;
                }
                if (GhostGap.Beacon(gap) > 0.0)
                {
                    Assert.LessOrEqual(beacon, lastBeacon, "the light, at " + gap);
                    Assert.Greater(wide, 8.0, "the light, at " + gap);
                    lastBeacon = beacon;
                }
                Assert.IsTrue(figure > 15.0 && GhostGap.ShowsFigure(gap) || GhostGap.Beacon(gap) >= 1.0, "nothing to see at " + gap);
            }
            Assert.AreEqual(1.0, GhostGap.Scale(-20.0));
            Assert.AreEqual(1.0, GhostGap.Scale(40.0));
            Assert.AreEqual(0.0, GhostGap.Beacon(20.0));
            Assert.AreEqual(0.0, GhostGap.Beacon(-200.0));

            // 100 m, 400 m and 800 m are not to be mistaken for each other
            double At(double gap) => GhostGap.BeaconHeight(gap) / (gap + 4.5);
            Assert.Greater(At(100.0), 1.7 * At(400.0));
            Assert.Greater(At(400.0), 1.15 * At(800.0));
        }

        [Test]
        public void EveryScreen_EitherView_ShowsIt_WhereverItIsAhead()
        {
            foreach (double aspect in Aspects)
            {
                for (double heading = -80.0; heading <= 80.0; heading += 10.0)
                {
                    foreach (bool chase in new[] { true, false })
                    {
                        AssertInSight(View(aspect, chase, heading), "aspect " + aspect + ", chase " + chase + ", heading " + heading);
                    }
                    AssertInSight(Shoulder(aspect, heading), "aiming, aspect " + aspect + ", heading " + heading);
                }
            }
        }

        private static void AssertInSight(GhostView view, string which)
        {
            foreach (double side in new[] { -GhostSide.Beside, GhostSide.Beside, GhostSide.Between, -GhostSide.Between })
            {
                foreach (double ahead in new[] { -300.0, -2.0, 0.0, 3.0, 9.0, 15.0, 40.0, 150.0, GhostGap.MostDrawn })
                {
                    double x = GhostPlace.Target(ahead, view, side);
                    string where = which + ", side " + side + ", ahead " + ahead;
                    Assert.LessOrEqual(Math.Abs(x), GhostPlace.MostAcross, "carried away: " + where);
                    if (ahead <= 0.0) Assert.AreEqual(side, x, where);

                    // Far off it may only be moved so far, so a view turned away from it does not show it
                    if (ahead < 9.0 || Math.Abs(x) > GhostPlace.MostAcross - 0.01) continue;
                    double sin = Math.Sin(view.Heading), cos = Math.Cos(view.Heading);
                    double dx = x + view.Back * sin - view.Right * cos, dz = ahead + view.Back * cos + view.Right * sin;
                    double depth = dz * cos + dx * sin;
                    double across = dx * cos - dz * sin;
                    Assert.Greater(depth, 0.5, where);
                    Assert.LessOrEqual(Math.Abs(across) / depth, view.TanHalfAcross * 0.9, "out of sight: " + where);
                }

                // Looking more or less down the slope, it is in sight all the way to the horizon
                if (Math.Abs(view.Heading) > 0.18) continue;
                foreach (double ahead in new[] { 9.0, 40.0, 150.0, GhostGap.MostDrawn })
                {
                    double x = GhostPlace.Target(ahead, view, side);
                    view.Across(ahead, out double left, out double right);
                    Assert.IsTrue(x >= left - 1e-9 && x <= right + 1e-9, which + ", ahead " + ahead);
                }
            }
        }

        [Test]
        public void AsTheViewTurns_AndTheGapGrows_ItsPlaceMovesSmoothly()
        {
            foreach (double aspect in Aspects)
            {
                for (int kind = 0; kind < 3; kind++)
                {
                    GhostView At(double heading) => kind == 2 ? Shoulder(aspect, heading) : View(aspect, kind == 1, heading);
                    string which = "aspect " + aspect + ", view " + kind;

                    foreach (double ahead in new[] { 1.0, 5.0, 12.0, 20.0, 40.0 })
                    {
                        double last = GhostPlace.Target(ahead, At(-85.0), -GhostSide.Beside);
                        for (double heading = -85.0; heading <= 85.0; heading += 0.1)
                        {
                            double x = GhostPlace.Target(ahead, At(heading), -GhostSide.Beside);
                            Assert.Less(Math.Abs(x - last), 0.35, which + ", ahead " + ahead + ", heading " + heading);
                            last = x;
                        }
                    }

                    for (double heading = -80.0; heading <= 80.0; heading += 20.0)
                    {
                        GhostView view = At(heading);
                        double last = GhostPlace.Target(-5.0, view, -GhostSide.Beside);
                        for (double ahead = -5.0; ahead < 120.0; ahead += 0.1)
                        {
                            double x = GhostPlace.Target(ahead, view, -GhostSide.Beside);
                            Assert.Less(Math.Abs(x - last), 0.8, which + ", ahead " + ahead + ", heading " + heading);
                            last = x;
                        }
                    }
                }
            }
        }

        [Test]
        public void OnAWideScreen_ItRidesBesideTheRider()
        {
            Assert.AreEqual(-GhostSide.Beside, GhostPlace.Target(0.0, View(16.0 / 9.0, true), -GhostSide.Beside));
            Assert.AreEqual(-GhostSide.Beside, GhostPlace.Target(2.0, View(16.0 / 9.0, true), -GhostSide.Beside), 0.01);
            Assert.AreEqual(-GhostSide.Beside, GhostPlace.Target(400.0, View(16.0 / 9.0, true), -GhostSide.Beside), 0.01);
        }

        [Test]
        public void NeverOnTopOfTheRider_AndNeverOffItsGap_WhateverTheRiderDoes()
        {
            var random = new Random(11);
            foreach (double aspect in Aspects)
            {
                var place = new GhostPlace();
                var side = new GhostSide();
                double gap = 0.0, gapSpeed = 0.0, heading = 0.0, riderX = 0.0, steer = 0.0;
                bool chase = true, left = true, right = true;
                double lastX = 0.0;
                int changes = 0;
                for (int i = 0; i < 60 * 240; i++)
                {
                    if (i % 90 == 0)
                    {
                        // Mostly near by, where there is something to go wrong
                        gapSpeed = (random.NextDouble() - 0.5) * 24.0 - 0.3 * gap;
                        steer = (random.NextDouble() - 0.5) * 160.0;
                        left = random.NextDouble() < 0.7;
                        right = random.NextDouble() < 0.7;
                    }
                    if (i % 900 == 0) chase = !chase;
                    gap += gapSpeed * Frame;
                    heading += (steer - heading) * 5.0 * Frame;
                    riderX += Math.Sin(heading * Math.PI / 180.0) * 25.0 * Frame;

                    side.Step(left, right, Frame);
                    place.Step(gap, View(aspect, chase, heading), side.Across, riderX, 20.0, Frame);
                    string at = "frame " + i + ", aspect " + aspect;
                    Assert.AreEqual(gap, place.Ahead, at);
                    Assert.IsTrue(GhostPlace.IsClear(place.Across, place.Ahead), at);

                    // It moves about the rider, it does not jump about them, but while nobody can see it
                    double moved = Math.Abs(place.Across - lastX);
                    if (i > 0 && moved > 1.1)
                    {
                        Assert.LessOrEqual(place.Presence, 0.0, at + ": moved " + moved);
                        changes++;
                    }
                    lastX = place.Across;
                }
                Assert.Less(changes, 60, "it is not for ever changing hands");
            }
        }

        [Test]
        public void ComingPastFromBehind_ItGoesByOnItsSide_InOneSmoothLine()
        {
            foreach (double aspect in Aspects)
            {
                foreach (double way in new[] { 1.0, -1.0 })
                {
                    var place = new GhostPlace();
                    GhostView view = View(aspect, true);
                    double lastX = 0.0;
                    for (int i = 0; i <= 600; i++)
                    {
                        // 50 m from one end to the other at 5 m/s, past the camera and past the rider
                        double ahead = way * (-25.0 + 5.0 * i * Frame);
                        place.Step(ahead, view, -GhostSide.Beside, 0.0, 25.0, Frame);
                        Assert.AreEqual(ahead, place.Ahead);
                        Assert.AreEqual(1.0, place.Presence);
                        Assert.Less(place.Across, 0.0, "on its own side all the way");
                        if (i > 0) Assert.Less(Math.Abs(place.Across - lastX), 0.12, "aspect " + aspect + ", ahead " + ahead);
                        lastX = place.Across;
                    }
                }
            }
        }

        [Test]
        public void LevelWithTheRider_ItChangesHandsUnseen_AndFurtherOffItGoesAcross()
        {
            GhostView view = View(16.0 / 9.0, true);
            var place = new GhostPlace();
            for (int i = 0; i < 60; i++) place.Step(1.0, view, -GhostSide.Beside, 0.0, 20.0, Frame);

            // Not for a moment's whim
            for (int i = 0; i < 20; i++) place.Step(1.0, view, GhostSide.Beside, 0.0, 20.0, Frame);
            Assert.AreEqual(1.0, place.Presence);
            Assert.Less(place.Across, -2.0);

            bool gone = false;
            for (int i = 0; i < 90; i++)
            {
                double was = place.Across;
                place.Step(1.0, view, GhostSide.Beside, 0.0, 20.0, Frame);
                Assert.AreEqual(1.0, place.Ahead, "it neither falls back nor runs on for it");
                if (was < 0.0 && place.Across > 0.0) gone = place.Presence <= 0.0;
            }
            Assert.IsTrue(gone);
            Assert.AreEqual(1.0, place.Presence);
            Assert.AreEqual(GhostSide.Beside, place.Across, 0.3);

            // Ahead of the rider there is room to ride over
            place.Reset();
            double last = 0.0;
            for (int i = 0; i < 180; i++)
            {
                place.Step(15.0, view, i < 60 ? -GhostSide.Beside : GhostSide.Beside, 0.0, 20.0, Frame);
                Assert.AreEqual(1.0, place.Presence);
                if (i > 0) Assert.Less(Math.Abs(place.Across - last), 0.2);
                last = place.Across;
            }
            Assert.AreEqual(GhostSide.Beside, place.Across, 0.3);
        }

        [Test]
        public void ItMovesAcrossWithTheRider()
        {
            // The rider cuts 40 m across the slope and back: it keeps beside them, a moment late
            foreach (double ahead in new[] { -3.0, 0.0, 15.0, 80.0 })
            {
                var place = new GhostPlace();
                GhostView view = View(16.0 / 9.0, true);
                for (int i = 0; i < 600; i++)
                {
                    double riderX = 20.0 * Math.Sin(i * Frame * 0.9);
                    place.Step(ahead, view, -GhostSide.Beside, riderX, 20.0, Frame);
                    if (i > 60) Assert.AreEqual(-GhostSide.Beside, place.Across, 1.1, "ahead " + ahead + ", frame " + i);
                }
            }
        }

        [Test]
        public void Cue_SaysBehind_AndLevelOnlyWhileItIsOutOfTheView()
        {
            var cue = new GhostCue();
            void Ride(double gap, bool seen, double seconds)
            {
                for (double t = 0.0; t < seconds; t += Frame) cue.Step(gap, seen, Frame);
            }

            Ride(60.0, true, 1.0);
            Assert.AreEqual(GhostCueKind.None, cue.Kind);
            Ride(60.0, false, 1.0);
            Assert.AreEqual(GhostCueKind.None, cue.Kind, "behind a brow, but the light over it says where");
            Ride(3.0, true, 1.0);
            Assert.AreEqual(GhostCueKind.None, cue.Kind, "one can see that it is there");
            Ride(3.0, false, 0.1);
            Assert.AreEqual(GhostCueKind.None, cue.Kind, "a shake of the view is no reason");
            Ride(3.0, false, 1.0);
            Assert.AreEqual(GhostCueKind.Level, cue.Kind);
            Assert.AreEqual(1.0, cue.Strength, 1e-9);

            // It changes over once, a metre behind, and back a metre ahead
            Ride(-0.9, true, 1.0);
            Assert.AreNotEqual(GhostCueKind.Behind, cue.Kind);
            Ride(-1.1, true, 0.5);
            Assert.AreEqual(GhostCueKind.Behind, cue.Kind);
            Ride(0.9, true, 0.5);
            Assert.AreEqual(GhostCueKind.Behind, cue.Kind);
            Ride(1.1, true, 0.5);
            Assert.AreEqual(GhostCueKind.None, cue.Kind);
            Assert.AreEqual(0.0, cue.Strength);

            // Fainter the further it is left behind, never gone
            double last = 1.0;
            foreach (double gap in new[] { -5.0, -40.0, -100.0, -150.0 })
            {
                Ride(gap, false, 1.0);
                Assert.Less(cue.Strength, last);
                last = cue.Strength;
            }
            Ride(-9000.0, false, 1.0);
            Assert.AreEqual(GhostCueKind.Behind, cue.Kind);
            Assert.AreEqual(GhostCue.Faintest, cue.Strength, 1e-9);

            for (int i = 0; i < 30; i++) cue.Leave(Frame);
            Assert.AreEqual(GhostCueKind.None, cue.Kind);
            Ride(-5.0, false, 1.0);
            cue.Reset();
            Assert.AreEqual(GhostCueKind.None, cue.Kind);
            Assert.AreEqual(0.0, cue.Strength);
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
