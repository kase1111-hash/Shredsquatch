using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Where a rider who falls in the trick park or the Alpine Lodge gets up: from every place there they could lie,
    /// on the snow, a roof, a ramp or something low, the spot the game would choose is close by and never up the
    /// mountain. The searches of OpenSnow and IndoorFloor, over the layouts instead of the colliders.
    /// </summary>
    [TestFixture]
    public class LodgeStandingTests
    {
        private static readonly TerrainFeatureSettings S = new TerrainFeatureSettings();

        private const double MostCarried = 6;

        private sealed class Place
        {
            public int Seed;
            public LodgePlan Plan;
            public int LeftWhereTheyLay;
            private readonly Dictionary<long, double> _rows = new Dictionary<long, double>();

            // The snow over the plan's zero, on the mesh's 4 m grid and straight between its corners
            private double Corner(long i, long j)
            {
                long key = i * 100000 + j;
                if (_rows.TryGetValue(key, out double y)) return y;
                double x = i * 4.0, z = j * 4.0;
                y = CourseMap.Drop(Plan.StartZ) - CourseMap.Drop(z) + TerrainFeatures.HeightOffset(Seed, S, x, z);
                _rows[key] = y;
                return y;
            }

            public double Snow(double x, double v, out double up)
            {
                double gx = (Plan.CentreX + x) / 4, gz = (Plan.StartZ + v) / 4;
                long i = (long)Math.Floor(gx), j = (long)Math.Floor(gz);
                double fx = gx - i, fz = gz - j, a = Corner(i, j), d = Corner(i + 1, j + 1);
                double sx, sz;
                if (fx >= fz)
                {
                    double b = Corner(i + 1, j);
                    sx = b - a;
                    sz = d - b;
                }
                else
                {
                    double c = Corner(i, j + 1);
                    sz = c - a;
                    sx = d - c;
                }
                up = 1 / Math.Sqrt(1 + (sx * sx + sz * sz) / 16);
                return a + sx * fx + sz * fz;
            }

            public static bool InZone(double x, double v) => Math.Abs(x) <= LodgePlan.HalfWidth && v >= LodgePlan.ZonesFrom && v <= LodgePlan.ZonesTo;

            // Nothing solid of the lodge within Reach of the point ProbeHeight over (x, y, v): what IndoorFloor.IsClear asks
            public bool Clear(double x, double y, double v)
            {
                double at = y + RiderRelocation.ProbeHeight, reach = RiderRelocation.Reach;
                foreach (LodgeSolid s in Plan.Solids)
                {
                    double dx = Math.Max(0, Math.Max(s.X0 - x, x - s.X1)), dv = Math.Max(0, Math.Max(s.V0 - v, v - s.V1));
                    if (dx * dx + dv * dv >= reach * reach) continue;
                    double near = Math.Max(s.V0, Math.Min(s.V1, v)), top = s.TopAt(near) - (s.Ride ? LodgeBoxes.UnderDeck : 0);
                    double low = s.Overhead ? s.UnderAt(near) : double.NegativeInfinity;
                    if (s.Ride && top < LodgeFloor.Height(near) + 0.1) continue;       // nothing of it stands over the snow
                    double dy = at > top ? at - top : at < low ? low - at : 0;
                    if (dx * dx + dv * dv + dy * dy < reach * reach) return false;
                }
                foreach (LodgeFence f in Plan.Fences)
                {
                    double away = Math.Max(0, LodgePlan.FenceDistance(f, x, v) - f.Thickness * 0.5);
                    double dy = Math.Max(0, at - LodgeFloor.Height(v) - f.Height);
                    if (away * away + dy * dy < reach * reach) return false;
                }
                return true;
            }

            // A wall as high as the rider's middle between two places
            public bool WallBetween(double x0, double y0, double v0, double x1, double y1, double v1)
            {
                double length = Math.Sqrt((x1 - x0) * (x1 - x0) + (v1 - v0) * (v1 - v0));
                int steps = (int)Math.Ceiling(length / 0.2);
                for (int i = 1; i < steps; i++)
                {
                    double t = (double)i / steps, x = x0 + (x1 - x0) * t, v = v0 + (v1 - v0) * t, y = y0 + (y1 - y0) * t + RiderRelocation.ProbeHeight;
                    foreach (LodgeSolid s in Plan.Solids)
                    {
                        if (x < s.X0 || x > s.X1 || v < s.V0 || v > s.V1 || y > s.TopAt(v)) continue;
                        if (!s.Overhead || y > s.UnderAt(v)) return true;
                    }
                    foreach (LodgeFence f in Plan.Fences)
                    {
                        if (LodgePlan.FenceDistance(f, x, v) < f.Thickness * 0.5 + 0.05 && y < LodgeFloor.Height(v) + f.Height) return true;
                    }
                    double park = v + CourseMap.TrickParkLength;
                    if (v < 0 && Math.Abs(Math.Abs(x) - TrickParkLayout.FenceHalf(park)) < 0.3) return true;
                }
                return false;
            }

            // The floor or deck at (x, v) looked for from just over a height (IndoorFloor.TryAt); NaN when there is none
            private double Floor(double x, double v, double nearY)
            {
                if (!InZone(x, v)) return double.NaN;
                double best = double.NaN;
                foreach (LodgeSolid s in Plan.Solids)
                {
                    if (!s.Ride || x < s.X0 || x > s.X1 || v < s.V0 || v > s.V1) continue;
                    double top = s.TopAt(v);
                    if (top <= nearY + 1 && !(top < best)) best = top;
                }
                if (!double.IsNaN(best)) return best;
                double snow = Snow(x, v, out double up);
                return up >= RiderRelocation.MinSnowUp && snow <= nearY + 1 ? snow : double.NaN;
            }

            public bool Open(double x, double v, out double y)
            {
                y = Snow(x, v, out double up);
                return up >= RiderRelocation.MinSnowUp && !SectionLayouts.BlocksRider(Seed, S, Plan.CentreX + x, Plan.StartZ + v);
            }

            // Where a rider lying at (x, y, v) gets up; false when the game has nowhere near for them. onFloor: they lie on a floor or a deck
            public bool GetUp(double x, double y, double v, bool onFloor, out double gx, out double gy, out double gv)
            {
                gx = x;
                gy = y;
                gv = v;
                bool inside = InZone(x, v);
                if (onFloor && (inside ? Clear(x, y, v) : Open(x, v, out _))) return true;

                bool beyond = false;
                for (int i = 0; i < RiderRelocation.Count; i++)
                {
                    RiderRelocation.Spot(i, out float dx, out float dz);
                    double sx = x + dx, sv = v + dz, sy;
                    // Off a floor they already lie on nobody is carried far: up where they are instead (PlayerController.StandIndoors)
                    if (inside && onFloor && dx * dx + dz * dz > MostCarried * MostCarried + 0.01)
                    {
                        LeftWhereTheyLay++;
                        return true;
                    }
                    if (inside)
                    {
                        sy = Floor(sx, sv, y);
                        if (double.IsNaN(sy) || !Clear(sx, sy, sv) || WallBetween(x, y, v, sx, sy, sv)) continue;
                    }
                    else if (!Open(sx, sv, out sy)) continue;
                    bool walled = !inside && WallBetween(x, y, v, sx, sy, sv);
                    if (walled && beyond) continue;
                    gx = sx;
                    gy = sy;
                    gv = sv;
                    if (!walled) return true;
                    beyond = true;
                }
                return beyond;
            }
        }

        // Both ways round, several seeds, cycles and lanes
        private static IEnumerable<Place> Places()
        {
            int left = 0, right = 0;
            foreach (int seed in new[] { 42, 7, 90210 })
            {
                for (int cycle = 0; cycle < 9; cycle += 4)
                {
                    var plan = new LodgePlan(seed, cycle, cycle / 4 - 1);
                    if ((plan.Side > 0 ? right : left) >= 3) continue;
                    if (plan.Side > 0) right++;
                    else left++;
                    yield return new Place { Seed = seed, Plan = plan };
                }
            }
            Assert.Greater(left, 0, "lodges both ways round");
            Assert.Greater(right, 0);
        }

        private sealed class Tally
        {
            public int Asked, Moved;
            public double Furthest, MostUp = double.NegativeInfinity, Sum;
            public string Where = "";

            public void Add(Place p, double x, double y, double v, bool onFloor, string what, double most)
            {
                string at = $"{what} at x {x:F1}, v {v:F1} (seed {p.Seed}, cycle {p.Plan.Cycle}, side {p.Plan.Side})";
                bool found = p.GetUp(x, y, v, onFloor, out double gx, out double gy, out double gv);
                Assert.IsTrue(found, "nowhere to get up from " + at);
                double far = Math.Sqrt((gx - x) * (gx - x) + (gv - v) * (gv - v));
                Asked++;
                Sum += far;
                if (far > 0) Moved++;
                if (far > Furthest)
                {
                    Furthest = far;
                    Where = at;
                }
                MostUp = Math.Max(MostUp, gy - y);
                Assert.LessOrEqual(far, most, "from " + at);
                Assert.LessOrEqual(gy - y, 5.0, "put up the hill from " + at);
                Assert.GreaterOrEqual(gv, v - 1e-6, "never further up the mountain than they fell, from " + at);
            }

            public void Tell(string of)
            {
                TestContext.WriteLine($"{of}: {Asked} places, {Moved} moved, {Sum / Math.Max(1, Moved):F1} m on average, at most {Furthest:F1} m ({Where}), at most {MostUp:F1} m up");
            }
        }

        [Test]
        public void FromEverywhereInTheLodge_ARiderGetsUpCloseBy()
        {
            var inside = new Tally();
            var outside = new Tally();
            int left = 0;
            foreach (Place p in Places())
            {
                for (double v = 0.5; v < CourseMap.LodgeLength; v += 2.5)
                {
                    for (double x = -80; x <= 80; x += 1.25)
                    {
                        // A body fits: on the floor of the forecourt, the halls, the courtyards, the coffee court and the
                        // terrace, and on the snow round the outside of the walls
                        if (p.Plan.FloorBlocked(x, v, 0.45)) continue;
                        double y = p.Snow(x, v, out _);
                        bool within = Place.InZone(x, v);
                        (within ? inside : outside).Add(p, x, y, v, true, within ? "the floor" : "the snow", 12);
                    }
                }
                left += p.LeftWhereTheyLay;
            }
            inside.Tell("inside");
            TestContext.WriteLine($"with no clear floor within {MostCarried} m, so up where they lay: {left}");
            Assert.Less(left, inside.Asked / 200, "a clear place to stand is never far");
            outside.Tell("forecourt, terrace and outside");
            Assert.Greater(inside.Asked, 70000);
            Assert.Greater(outside.Asked, 100000);
        }

        [Test]
        public void FromEveryRoofRampAndLedge_ARiderGetsUpCloseBy()
        {
            var decks = new Tally();
            var low = new Tally();
            foreach (Place p in Places())
            {
                foreach (LodgeSolid s in p.Plan.Solids)
                {
                    if (s.Overhead) continue;
                    double height = s.TopAt(s.MidV) - LodgeFloor.Height(s.MidV);
                    // What a rider can come to lie on: every deck, and whatever a hop reaches
                    if (!s.Ride && height > 3) continue;
                    double stepX = Math.Max(0.25, (s.X1 - s.X0) / 8), stepV = Math.Max(0.25, Math.Min(2, (s.V1 - s.V0) / 4));
                    for (double x = s.X0 + stepX * 0.5; x < s.X1; x += stepX)
                    {
                        for (double v = s.V0 + stepV * 0.5; v < s.V1; v += stepV)
                        {
                            if (s.Ride) decks.Add(p, x, s.TopAt(v), v, true, "the " + s.Kind, 12);
                            else low.Add(p, x, s.TopAt(v), v, false, "the " + s.Kind, s.Kind == LodgeSolidKind.Bed ? 16 : 12);
                        }
                    }
                }
            }
            decks.Tell("roofs, ramps and pads");
            low.Tell("on something low");
            Assert.Greater(decks.Asked, 5000);
            Assert.Greater(low.Asked, 5000);
        }

        [Test]
        public void FromEverywhereInThePark_ARiderGetsUpCloseBy()
        {
            var pipe = new Tally();
            var rest = new Tally();
            foreach (Place p in Places())
            {
                for (double park = 1; park < CourseMap.TrickParkLength; park += 3)
                {
                    for (double x = -256; x < 256; x += 2)
                    {
                        double y = p.Snow(x, park - CourseMap.TrickParkLength, out _);
                        bool inPipe = Math.Abs(x - TrickParkLayout.PipeX) <= TrickParkLayout.PipeDeck
                            && park > TrickParkLayout.PipeTop && park < TrickParkLayout.PipeBottom;
                        (inPipe ? pipe : rest).Add(p, x, y, park - CourseMap.TrickParkLength, true, inPipe ? "the half pipe" : "the park", 12);
                    }
                }
            }
            pipe.Tell("the half pipe");
            rest.Tell("the rest of the park");
            Assert.Greater(pipe.Asked, 5000);
        }

        [Test]
        public void ARiderWhoFellBesideAFence_StaysOnTheirSideOfIt()
        {
            foreach (Place p in Places())
            {
                for (double v = -700; v < 100; v += 1.3)
                {
                    double wall = v < 0 ? TrickParkLayout.FenceHalf(v + CourseMap.TrickParkLength) : LodgePlan.LaneOuter;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (double off = 0.55; off < 4; off += 0.5)
                        {
                            double x = side * (wall - off);
                            Assert.IsTrue(p.GetUp(x, p.Snow(x, v, out _), v, true, out double gx, out _, out double gv));
                            double there = gv < 0 ? TrickParkLayout.FenceHalf(gv + CourseMap.TrickParkLength) : LodgePlan.LaneOuter;
                            Assert.Less(side * gx, there, $"through the fence from x {x:F1}, v {v:F1}");
                        }
                    }
                }
            }
        }

        [Test]
        public void TheRulesForPickups_AreAsTheyWere_AndNoRiderStandsInASolid()
        {
            foreach (Place p in Places())
            {
                double lodge = p.Plan.StartZ, park = lodge - CourseMap.TrickParkLength, c = p.Plan.CentreX;
                foreach (double v in new[] { 20.0, 60, 300, 560, 660, 700 })
                {
                    Assert.IsTrue(SectionLayouts.Blocks(p.Seed, S, c, lodge + v), "no pickup in the lodge, v " + v);
                }
                Assert.IsFalse(SectionLayouts.BlocksRider(p.Seed, S, c, lodge + 60), "the forecourt");
                Assert.IsFalse(SectionLayouts.BlocksRider(p.Seed, S, c, lodge + 690), "the terrace");
                Assert.IsTrue(SectionLayouts.Blocks(p.Seed, S, c + TrickParkLayout.PipeX, park + 320), "no pickup in the half pipe");
                Assert.IsFalse(SectionLayouts.BlocksRider(p.Seed, S, c + TrickParkLayout.PipeX, park + 320), "but its floor is a place to stand");

                foreach (LodgeSolid s in p.Plan.Solids)
                {
                    if (!s.Overhead) Assert.IsTrue(SectionLayouts.BlocksRider(p.Seed, S, c + s.MidX, lodge + s.MidV), s.Kind.ToString());
                }
                var items = new List<TrickParkItem>();
                TrickParkLayout.ItemsInRect(p.Seed, S, c - 256, park, c + 256, lodge, items);
                foreach (TrickParkItem t in items)
                {
                    if (t.Kind != TrickParkItemKind.Box && t.Kind != TrickParkItemKind.Stump && t.Kind != TrickParkItemKind.SnowCat && t.Kind != TrickParkItemKind.Rail && t.Kind != TrickParkItemKind.Spine
                        && t.Kind != TrickParkItemKind.Wallride && t.Kind != TrickParkItemKind.Fence && t.Kind != TrickParkItemKind.Kicker) continue;
                    double along = t.Kind == TrickParkItemKind.Fence ? 0 : t.Kind == TrickParkItemKind.Kicker ? -1 : t.Length * 0.5;
                    Assert.IsTrue(SectionLayouts.BlocksRider(p.Seed, S, t.X, t.Z + along), t.Kind.ToString());
                }
                // The arrows' pad stands on the line between two lanes: both have it
                double pad = park + TrickParkShapes.PadReach - 2;
                Assert.IsTrue(SectionLayouts.BlocksRider(p.Seed, S, c + 254.6, pad) && SectionLayouts.BlocksRider(p.Seed, S, c - 254.6, pad));
            }
            Assert.IsFalse(SectionLayouts.BlocksRider(42, new TerrainFeatureSettings { Sections = false }, 40, CourseMap.SectionStart(CourseSection.Lodge, 0) + 200));
            Assert.IsFalse(SectionLayouts.BlocksRider(42, null, 40, CourseMap.SectionStart(CourseSection.Lodge, 0) + 200));
        }
    }
}
