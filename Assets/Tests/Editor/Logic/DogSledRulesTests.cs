using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A dogsled's ride: it gets away from a stand by itself, keeps going on the flat and up a rise, is quicker for a rider who crouches and
    /// steers little, never runs away, and brakes and turns well enough for every place its race goes through.
    /// </summary>
    [TestFixture]
    public class DogSledRulesTests
    {
        private const float Flat = 0f, Lake = 0.04f, Ordinary = 0.23f, Couloir = 0.42f;

        private static float Frame(float speed, float grade, bool crouched, bool braking, float dt, float bend = 0f, float grip = 1f, float scale = 1f)
            => DogSledRules.Step(speed, BoardSpeed.SlopeAngle(grade), crouched, braking, bend, false, grip, scale, dt);

        // km/h after so many seconds
        private static float After(float seconds, float grade, bool crouched = false, float fromKmh = 0f, float dt = 1f / 60f, float bend = 0f)
        {
            float speed = fromKmh / 3.6f;
            int frames = (int)Math.Round(seconds / dt);
            for (int i = 0; i < frames; i++) speed = Frame(speed, grade, crouched, false, dt, bend);
            return speed * 3.6f;
        }

        private static float MetresToSlow(float fromKmh, float toKmh, float grade, float grip = 1f)
        {
            const float dt = 1f / 60f;
            float speed = fromKmh / 3.6f, metres = 0f;
            while (speed * 3.6f > toKmh && metres < 1000f)
            {
                speed = Frame(speed, grade, false, true, dt, 0f, grip);
                metres += speed * dt;
            }
            return metres;
        }

        [Test]
        public void TheTeam_PullsItAwayFromAStand_EverywhereButUpAWall()
        {
            Assert.That(After(4f, Flat), Is.InRange(24f, 40f), "on level snow");
            Assert.Greater(After(6f, Ordinary), 40f, "down the hill");
            Assert.Greater(After(6f, -0.1f), 18f, "and up a small one");
            Assert.Greater(After(30f, -0.4f), 8f);
        }

        [Test]
        public void ADecentRider_CruisesAt60To65_AndAGoodOne_Reaches72To76()
        {
            foreach (float grade in new[] { 0.16f, 0.2f, Ordinary, 0.28f })
            {
                Assert.That(After(40f, grade), Is.InRange(60f, 65f), "standing, at " + grade);
                Assert.That(After(40f, grade, true), Is.InRange(72f, 77f), "crouched, at " + grade);
            }
            Assert.That(After(40f, Lake), Is.InRange(45f, 50f), "over the lake");
            Assert.That(After(40f, Lake, true), Is.InRange(53f, 60f));
            Assert.Greater(After(40f, -0.05f), 30f, "up a rise");
        }

        [Test]
        public void NothingMakesItRunAway()
        {
            Assert.That(After(60f, Couloir, true), Is.InRange(76f, 83f));
            for (float grade = -1f; grade <= 2f; grade += 0.1f)
            {
                Assert.LessOrEqual(After(60f, grade, true, 120f), DogSledRules.LimitKmh + 0.01f);
                Assert.GreaterOrEqual(After(60f, grade), 0f);
            }
            Assert.Greater(DogSledRules.Limit(1.4f), DogSledRules.Limit(1f), "but a can of nitro counts");
            Assert.LessOrEqual(DogSledRules.Limit(9f) * 3.6f, 104f);
        }

        [Test]
        public void ASteadyHand_IsQuicker()
        {
            Assert.Less(After(30f, Ordinary, true, 0f, 1f / 60f, 1f), After(30f, Ordinary, true) - 6f, "right over all the time");
            Assert.Greater(After(30f, Ordinary, true, 0f, 1f / 60f, 0.25f), After(30f, Ordinary, true) - 1f, "a little steering is free");
        }

        [Test]
        public void TheClaw_StopsIt_InTimeForTheTightestPlaces()
        {
            Assert.Less(MetresToSlow(76f, 41f, Ordinary), 45f);
            Assert.Less(MetresToSlow(76f, 41f, Couloir), 60f);
            Assert.Less(MetresToSlow(76f, 0f, Flat), 60f, "to a stand");
            Assert.Greater(MetresToSlow(60f, 30f, Flat, 0.2f), MetresToSlow(60f, 30f, Flat), "ice gives it less to bite in");
            Assert.AreEqual(0f, Frame(0.01f, Couloir, false, true, 0.1f), "and there it stays");
            Assert.AreEqual(0f, Frame(0f, Couloir, false, true, 0.1f));
        }

        [Test]
        public void ItRidesTheSame_AtAnyFrameRate()
        {
            foreach (float grade in new[] { -0.1f, Flat, Ordinary })
            {
                Assert.AreEqual(After(5f, grade, true, 0f, 1f / 30f), After(5f, grade, true, 0f, 1f / 144f), 0.8f, "at " + grade);
            }
            Assert.AreEqual(3f, DogSledRules.Step(3f, 10f, false, false, 0f, false, 1f, 1f, 0f), "no time, no change");
            Assert.AreEqual(3f, DogSledRules.Step(3f, 10f, false, false, 0f, false, 1f, 1f, float.NaN));
            Assert.IsFalse(float.IsNaN(DogSledRules.Step(3f, float.NaN, true, false, 0f, false, 1f, float.NaN, 0.02f)));
        }

        [Test]
        public void ItsBends_AreWide_ButTightEnoughForItsWay()
        {
            for (float kmh = 25f; kmh <= 80f; kmh += 5f)
            {
                float v = kmh / 3.6f, rate = DogSledRules.TurnRate(v, 1f) * (float)Math.PI / 180f;
                Assert.Greater(rate * v, Math.Min(DogRaceLine.SideGrip * 1.2, 1.1 * v), "at " + kmh + " it holds more than the way asks");
                Assert.Less(rate * v, 12f, "and yet it is a sled");
            }
            Assert.Greater(DogSledRules.TurnRate(0f, 1f), 20f, "it can be turned on the spot");
            Assert.Less(DogSledRules.TurnRate(15f, 0.3f), DogSledRules.TurnRate(15f, 1f));

            // Never right round, and always back
            Assert.AreEqual(1f, DogSledRules.Turn(1f, 10f, 1f, 79f, 80f, 1f), 1e-4f);
            Assert.AreEqual(0f, DogSledRules.Turn(1f, 10f, 1f, 85f, 80f, 1f));
            Assert.Less(DogSledRules.Turn(-1f, 10f, 1f, 85f, 80f, 0.1f), 0f);
            Assert.AreEqual(-DogSledRules.Turn(0.6f, 10f, 1f, 0f, 80f, 0.1f), DogSledRules.Turn(-0.6f, 10f, 1f, 0f, 80f, 0.1f), 1e-6f);
        }

        [Test]
        public void TheRider_LeansIn_AndTheBackSwingsOut_ALittle()
        {
            float lean = DogSledRules.Lean(DogSledRules.TurnRate(18f, 1f), 18f);
            Assert.That(lean, Is.InRange(15f, 24f));
            Assert.AreEqual(-lean, DogSledRules.Lean(-DogSledRules.TurnRate(18f, 1f), 18f), 1e-4f);
            Assert.That(DogSledRules.Swing(lean, 1f), Is.InRange(4f, 9f));
            Assert.Greater(DogSledRules.Swing(lean, 0.2f), DogSledRules.Swing(lean, 1f), "more on ice");
        }

        [Test]
        public void AFoot_KicksAlong_FromAStandAndUphill()
        {
            Assert.AreEqual(1f, DogSledRules.Kick(10f, Flat, false, false));
            Assert.AreEqual(0f, DogSledRules.Kick(0f, Flat, false, false), "not at the gate");
            Assert.AreEqual(0f, DogSledRules.Kick(50f, Ordinary, false, false));
            Assert.AreEqual(1f, DogSledRules.Kick(30f, -0.1f, false, false));
            Assert.AreEqual(0f, DogSledRules.Kick(10f, Flat, true, false));
            Assert.AreEqual(0f, DogSledRules.Kick(10f, Flat, false, true));
        }

        private struct Lap
        {
            public double Kmh, Minutes, MostAside, SlowestKmh;
        }

        // One lap of the race's way as somebody rides it: steering at what is ahead, braking for what cannot be ridden flat out
        private static Lap Ride(int seed, bool crouched)
        {
            const float dt = 1f / 30f;
            var s = new TerrainFeatureSettings();
            RideProfile sled = RideProfile.DogSled;
            double z = DogRaceRules.LapZ(0) + 40, end = z + 0.98 * DogRaceRules.LapLength, x = DogRaceLine.XAt(seed, s, 0, z), metres = 0, seconds = 0;
            float speed = 0f, steer = 0f, heading = 0f;
            var lap = new Lap { SlowestKmh = 999 };
            while (z < end && seconds < 3600)
            {
                double ahead = 5 + 0.55 * speed, aim = Math.Atan2(DogRaceLine.XAt(seed, s, 0, z + ahead) - x, ahead) * 180 / Math.PI;
                float stick = Math.Max(-1f, Math.Min(1f, (float)(aim - heading) * 0.11f));
                bool brake = false;
                for (double look = 0; look <= 45 && !brake; look += 5)
                {
                    double safe = DogRaceLine.SafeKmh(seed, s, 0, z + look) / 3.6;
                    brake = speed > safe + 0.3 && speed * speed - safe * safe > 2 * 3.6 * look;
                }
                steer = sled.Steer(steer, stick, dt);
                heading += DogSledRules.Turn(steer, speed, 1f, heading, 80f, dt);
                double cos = Math.Cos(heading * Math.PI / 180), grade = CourseMap.Grade(z);
                speed = DogSledRules.Step(speed, BoardSpeed.SlopeAngle((float)(grade * cos)), crouched && !brake, brake, steer, false, 1f, 1f, dt);
                double run = speed * dt / Math.Sqrt(1 + grade * grade * cos * cos);
                z += run * cos;
                x += run * Math.Sin(heading * Math.PI / 180);
                metres += speed * dt;
                seconds += dt;
                lap.MostAside = Math.Max(lap.MostAside, Math.Abs(DogRaceLine.XAt(seed, s, 0, z) - x));
                if (seconds > 20) lap.SlowestKmh = Math.Min(lap.SlowestKmh, speed * 3.6);
            }
            lap.Kmh = metres / seconds * 3.6;
            lap.Minutes = seconds / 60;
            return lap;
        }

        [Test]
        public void ALapOfTheRace_CanBeRidden_AsQuicklyAsItsRivalsAsk()
        {
            Lap decent = Ride(42, false), good = Ride(42, true);
            TestContext.WriteLine("standing {0:0.0} km/h, {1:0.0} min, {2:0.00} m off, never under {3:0}; crouched {4:0.0} km/h, {5:0.0} min, {6:0.00} m off, never under {7:0}",
                decent.Kmh, decent.Minutes, decent.MostAside, decent.SlowestKmh, good.Kmh, good.Minutes, good.MostAside, good.SlowestKmh);
            Assert.That(decent.Kmh, Is.InRange(57.0, 64.0), "Normal is won by somewhat over a steady 62");
            Assert.That(good.Kmh, Is.InRange(68.0, 77.0), "and Hard at a steady 70");
            Assert.Less(good.MostAside, 2.5, "without leaving the way");
        }
    }
}
