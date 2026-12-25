using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The second rail of a mine shaft (TwinRailRules): only a fall toward it, only as often as the difficulty allows, and then
    /// always. The hop across is flown here frame by frame as the game does it (GrindLineGate, then SnowboardPhysics, then
    /// RailGrindController) over the snow of real shafts' slopes.
    /// </summary>
    [TestFixture]
    public class TwinRailRulesTests
    {
        private static readonly Difficulty[] All = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        [Test]
        public void OnlyAFallTowardTheOtherRail_IsCaught()
        {
            Assert.IsTrue(TwinRailRules.Toward(1, 2.4f), "to the right, and it is on the right");
            Assert.IsTrue(TwinRailRules.Toward(-1, -2.4f));
            Assert.IsFalse(TwinRailRules.Toward(-1, 2.4f), "outward, into the wall");
            Assert.IsFalse(TwinRailRules.Toward(1, -2.4f));
            Assert.IsFalse(TwinRailRules.Toward(0, 2.4f));
            Assert.IsFalse(TwinRailRules.Toward(1, 9f), "too far to reach");
            Assert.IsTrue(TwinRailRules.Toward(1, 2f * (float)MineShaftShape.RailAcross));
        }

        [Test]
        public void EasyCatchesAlways_NormalAgainAfterAWhile_HardOnce_ExtremeOnceForWhoSteers()
        {
            const float tilt = 1f, with = 0.8f, idle = 0f, plenty = 100f;
            bool Caught(Difficulty d, int used, float since, float steering, float left = plenty)
            {
                TwinRailRules.Chance chance = TwinRailRules.Of(d);
                return TwinRailRules.Catches(in chance, used, since, tilt, steering, left);
            }

            foreach (Difficulty d in All)
            {
                Assert.IsTrue(Caught(d, 0, 0f, with), d.ToString());
                Assert.IsFalse(Caught(d, 0, 0f, with, TwinRailRules.LeastLeft - 1f), d + ": the rail is all but over");
                Assert.AreEqual(d != Difficulty.Extreme, Caught(d, 0, 0f, idle), d.ToString());
                Assert.AreEqual(d == Difficulty.Easy, Caught(d, 1, 1f, with), d.ToString());
                Assert.AreEqual(!Difficulties.IsHardOrMore(d), Caught(d, 1, 10f, with), d + ": earned back");
            }
            Assert.IsFalse(Caught(Difficulty.Extreme, 0, 0f, -0.8f), "steering further over");
            TwinRailRules.Chance extreme = TwinRailRules.Of(Difficulty.Extreme);
            Assert.IsTrue(TwinRailRules.Catches(in extreme, 0, 0f, -1f, -0.8f, plenty), "the same to the other side");
        }

        [Test]
        public void TheHarderTheMode_TheFurtherOverTheyLand_TheWayTheyCame()
        {
            float last = -1f;
            foreach (Difficulty d in All)
            {
                TwinRailRules.Chance chance = TwinRailRules.Of(d);
                Assert.Greater(chance.StartTilt, last, d.ToString());
                Assert.Less(chance.StartTilt, 0.6f, d + ": there is time to steer back");
                foreach (int side in new[] { -1, 1 })
                {
                    float tilt = TwinRailRules.LandingTilt(in chance, side);
                    Assert.AreEqual(chance.StartTilt, Math.Abs(tilt), 1e-6f);
                    if (tilt != 0f) Assert.AreEqual(side, GrindFallRules.Side(tilt), "left alone they would fall on that way, not back between the rails");
                }
                last = chance.StartTilt;
            }
        }

        // The snow of a slope of one grade with waves and a cross slope as strong as shafts stand on, on the ground's own 4 m grid
        internal static Func<double, double, double> Slope(double grade, double wave, double cross)
        {
            double At(double x, double z) => -grade * z + wave * Math.Sin(z / 23.0 + 0.3 * Math.Sin(x / 17.0)) + cross * x;
            return (x, z) =>
            {
                double gx = x / 4, gz = z / 4;
                int i = (int)Math.Floor(gx), j = (int)Math.Floor(gz);
                return TerrainSurface.PlanarHeight((float)At(4 * i, 4 * j), (float)At(4 * i + 4, 4 * j), (float)At(4 * i, 4 * j + 4), (float)At(4 * i + 4, 4 * j + 4),
                    (float)(gx - i), (float)(gz - j));
            };
        }

        private static double On(RailLinePlan plan, double z)
        {
            int i = 0;
            while (i < plan.Count - 2 && z > plan.Z[i + 1]) i++;
            return plan.HeightOn(i, (z - plan.Z[i]) / (plan.Z[i + 1] - plan.Z[i]));
        }

        [Test]
        public void ASlipTowardTheOtherRail_LandsOnIt_AtAnyFrameRate_OverEverySlopeAShaftStandsOn()
        {
            const float gravity = 20f, radius = 0.3f, skin = 0.08f;
            int flights = 0;
            float worst = 0f;
            foreach (double grade in new[] { 0.11, 0.17, 0.23, 0.3, 0.36, 0.45 })
            foreach (double wave in new[] { 0.0, 0.9 })
            foreach (double cross in new[] { -0.12, 0.0, 0.12 })
            {
                Func<double, double, double> snow = Slope(grade, wave, cross);
                var ride = new BigRide { X = 12, Z = 3116, Kind = BigRideKind.MineShaft, Side = 1 };
                var shaft = new MineShaft(in ride, snow, 0, 3072);
                RailLinePlan[] rails = { RailLinePlan.Make(shaft.Rail(-1, false)), RailLinePlan.Make(shaft.Rail(1, false)) };
                foreach (int fps in new[] { 20, 30, 60, 120, 144 })
                foreach (float kmh in new[] { 20f, 45f, 80f, 110f })
                foreach (int from in new[] { 0, 1 })
                foreach (double v0 in new[] { 60.0, 131.5, 200.0 })
                foreach (float gust in new[] { 0f, 2.5f })
                {
                    float dt = 1f / fps, speed = kmh / 3.6f, seconds = TwinRailRules.Seconds(gravity);
                    RailLinePlan here = rails[from], there = rails[1 - from];
                    double z = ride.Z + v0, x = here.X[0], target = there.X[0];
                    double y = On(here, z) + CrestPop.RestGap(radius, skin, (float)(1 / Math.Sqrt(1 + grade * grade)));
                    float climb = (float)(On(there, z + speed * seconds) - On(here, z));
                    float vy = TwinRailRules.Rise(climb, seconds, gravity), air = 0f;
                    string name = $"grade {grade} wave {wave} cross {cross} {fps} fps {kmh} km/h from {from} at {v0}, gust {gust}";

                    bool landed = false;
                    double peak = 0;
                    for (int frame = 0; frame < 2 * fps && !landed; frame++)
                    {
                        // The gate opens a deck by where the rider is, then the physics looks what is under them
                        float over = (float)(y - On(there, z)), aside = (float)(x - target);
                        bool open = GrindLineRules.Open((float)(z - there.Z[0]), (float)there.Length, aside, over, false, 0f, false, false, false);
                        double slope = (On(there, z + 0.5) - On(there, z - 0.5)), ny = 1 / Math.Sqrt(1 + slope * slope);
                        float reach = CrestPop.TouchdownReach(radius, skin, (float)ny), into = (float)(ny * (vy - slope * speed));
                        if (open && CrestPop.Touchdown(false, over, reach, into))
                        {
                            landed = true;
                            worst = Math.Max(worst, Math.Abs(aside));
                            break;
                        }

                        // The rail left must not catch them again, nor the snow between the two
                        float back = (float)(y - On(here, z));
                        if (GrindLineRules.Open((float)(z - here.Z[0]), (float)here.Length, (float)(x - here.X[0]), back, false, 0f, false, false, false))
                        {
                            Assert.IsFalse(CrestPop.Touchdown(false, back, reach, into), name + ": back on the rail they fell from");
                        }
                        Assert.IsFalse(CrestPop.Touchdown(false, (float)(y - snow(x, z)), reach, into), name + ": down between the rails");

                        air += dt;
                        vy -= gravity * dt;
                        float side = TwinRailRules.Sideways((float)(target - x), seconds * TwinRailRules.OverBy - air + dt, dt);
                        x += side * dt + gust * dt * (frame % 2 == 0 ? 1 : -1);
                        y += vy * dt;
                        z += speed * dt;
                        peak = Math.Max(peak, y - shaft.Floor(z - ride.Z));
                        Assert.Less(Math.Abs(x - ride.X), MineShaftShape.HalfInside - radius - skin, name + ": into the wall");
                    }

                    Assert.IsTrue(landed, name);
                    Assert.Less(peak + 1.8 + skin, MineShaftShape.Headroom, name + ": a head on the roof");
                    flights++;
                }
            }
            Assert.Greater(flights, 8000);
            Assert.Less(worst, 0.5f, "well on it, not on its edge");
        }

        [Test]
        public void TheHop_IsSmall_AndTakesAboutHalfASecond()
        {
            float t = TwinRailRules.Seconds(20f);
            Assert.That(t, Is.InRange(0.35f, 0.6f));
            Assert.Less(t, GrindLineRules.HopTime, "the grind is held that long");
            float up = TwinRailRules.Rise(0f, t, 20f);
            Assert.AreEqual(0f, up * t - 10f * t * t, 1e-4f, "level rails: as high as it began");
            Assert.AreEqual(TwinRailRules.HopRise, up * up / 40f, 1e-3f);
            Assert.AreEqual(-1.5f, TwinRailRules.Rise(-1.5f, t, 20f) * t - 10f * t * t, 1e-4f);
        }
    }
}
