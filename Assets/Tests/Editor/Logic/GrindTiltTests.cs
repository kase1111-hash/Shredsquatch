using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Staying on a rail from Normal up (GrindTilt): the same at any frame rate, no fall out of the blue,
    /// a skill that pays, and what a fall does (GrindFallRules). The riders are models: one who sees the tilt
    /// so many seconds late, presses a key when it is past what they notice, looks away now and then and
    /// sometimes presses the wrong one.
    /// </summary>
    [TestFixture]
    public class GrindTiltTests
    {
        /// <summary>A model of someone at the keys.</summary>
        private struct Player
        {
            public float Reaction, Notices, LapseEvery, Lapse, Ahead, WrongKey;
        }

        private static readonly Difficulty[] Tilting = { Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        private static readonly Player Poor = new Player { Reaction = 0.42f, Notices = 0.30f, LapseEvery = 7f, Lapse = 0.9f, Ahead = 0.10f, WrongKey = 0.06f };
        private static readonly Player Decent = new Player { Reaction = 0.30f, Notices = 0.20f, LapseEvery = 14f, Lapse = 0.6f, Ahead = 0.20f, WrongKey = 0.02f };
        private static readonly Player Good = new Player { Reaction = 0.21f, Notices = 0.12f, LapseEvery = 30f, Lapse = 0.4f, Ahead = 0.25f, WrongKey = 0.005f };

        private struct Ride
        {
            public float Metres, Seconds, Tilt;
        }

        // One ride of a rail of so many metres: a bend every knot, some hops, some wind
        private static Ride RideRail(Difficulty difficulty, Player player, int seed, float metres, float scale = 1f,
            float hopEvery = 0f, bool bike = false, float wind = 0f, float fps = 60f, bool handsOff = false, float knotEvery = 8f, float bend = 5f)
        {
            var random = new Random(seed);
            double Next() => random.NextDouble();
            double Gauss() => Math.Sqrt(-2 * Math.Log(1 - Next())) * Math.Cos(2 * Math.PI * Next());

            var tilt = new GrindTilt();
            GrindTilt.Feel feel = GrindTilt.FeelOf(difficulty);
            float start = Math.Max(-feel.MostStart, Math.Min(feel.MostStart, (float)(Gauss() * 0.18)));
            tilt.Start(feel, scale, start, (float)Next(), (float)Next(), (float)Next());

            float dt = 1f / fps, kmh = 55f, gone = 0f, t = 0f, nextKnot = knotEvery, nextHop = hopEvery;
            int lag = Math.Max(1, (int)(player.Reaction / dt));
            var seen = new float[lag];
            var speed = new float[lag];
            float before = tilt.Value, lapse = 0f, wrong = 0f, last = 0f;
            for (int i = 0; ; i++)
            {
                int slot = i % lag;
                float late = i >= lag ? seen[slot] : 0f, trend = i >= lag ? speed[slot] : 0f;
                seen[slot] = tilt.Value;
                speed[slot] = (tilt.Value - before) / dt;
                before = tilt.Value;

                float see = late + player.Ahead * trend + (float)Gauss() * 0.03f;
                float want = Math.Abs(see) > player.Notices ? Math.Sign(see) : 0f;
                lapse = Next() < dt / player.LapseEvery ? player.Lapse : lapse - dt;
                if (lapse > 0f || handsOff) want = 0f;
                wrong -= dt;
                if (want != 0f && want != last)
                {
                    last = want;
                    if (Next() < player.WrongKey) wrong = 0.25f;
                }
                if (wrong > 0f) want = -want;

                if (hopEvery > 0f && t >= nextHop)
                {
                    tilt.Landed();
                    nextHop += hopEvery;
                }
                if (gone >= nextKnot)
                {
                    nextKnot += knotEvery;
                    tilt.Kink((float)Gauss() * bend, 0f);
                }
                if (tilt.Step(want, kmh, dt, false, bike, wind)) return new Ride { Metres = gone, Seconds = t, Tilt = tilt.Value };
                t += dt;
                gone += kmh / 3.6f * dt;
                kmh = Math.Min(80f, kmh + 5f * dt);
                if (gone >= metres) return new Ride { Metres = metres, Seconds = t, Tilt = tilt.Value };
            }
        }

        private static float Held(Difficulty difficulty, Player player, float metres, int rides = 400, float scale = 1f, float hopEvery = 0f, bool bike = false, float wind = 0f, float fps = 60f, bool handsOff = false)
        {
            int held = 0;
            for (int i = 0; i < rides; i++)
            {
                if (RideRail(difficulty, player, 1000 + i, metres, scale, hopEvery, bike, wind, fps, handsOff).Metres >= metres) held++;
            }
            return 100f * held / rides;
        }

        [Test]
        public void EasyKeepsTheOldBalance_TheOthersTilt()
        {
            Assert.IsFalse(GrindTilt.Applies(Difficulty.Easy));
            Assert.IsTrue(GrindTilt.Applies(Difficulty.Normal));
            Assert.IsTrue(GrindTilt.Applies(Difficulty.Hard));
            Assert.IsTrue(GrindTilt.Applies(Difficulty.Extreme));
        }

        [TestCase(Difficulty.Normal)]
        [TestCase(Difficulty.Hard)]
        [TestCase(Difficulty.Extreme)]
        public void TheSameSteering_ComesOutTheSameAtAnyFrameRate(Difficulty difficulty)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                float at30 = Steered(difficulty, seed, 30f), at60 = Steered(difficulty, seed, 60f), at120 = Steered(difficulty, seed, 120f);
                // Which step a teeter starts in is a frame's own business: that is what the room is for
                Assert.AreEqual(at60, at30, 0.05f, "30 a second, seed " + seed);
                Assert.AreEqual(at60, at120, 0.05f, "120 a second, seed " + seed);
            }
        }

        // The tilt after 1.1 s of a fixed pattern of pushes
        private static float Steered(Difficulty difficulty, int seed, float fps)
        {
            var random = new Random(seed);
            var tilt = new GrindTilt();
            tilt.Start(GrindTilt.FeelOf(difficulty), 1f, 0.1f, (float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
            int frames = (int)Math.Round(1.1f * fps);
            for (int i = 0; i < frames; i++)
            {
                float t = i / fps;
                float steer = t >= 0.5f && t < 0.7f ? 1f : t >= 1f && t < 1.1f ? -1f : 0f;
                if (tilt.Step(steer, 70f, 1f / fps, false, false, 0f)) break;
            }
            return tilt.Value;
        }

        [Test]
        public void HandsOff_FallsWithinSeconds_ButNeverAtOnce()
        {
            foreach (Difficulty difficulty in Tilting)
            {
                var seconds = new float[300];
                for (int i = 0; i < seconds.Length; i++) seconds[i] = RideRail(difficulty, Decent, i, 5000f, handsOff: true, bend: 0f).Seconds;
                Array.Sort(seconds);
                Assert.Greater(seconds[0], 0.6f, difficulty + ": the soonest fall");
                Assert.Less(seconds[seconds.Length - 1], 9f, difficulty + ": the latest");
                Assert.That(seconds[seconds.Length / 2], Is.InRange(1.2f, 3.5f), difficulty + ": the usual one");
            }
        }

        [Test]
        public void OnNormal_ASteadyHandHoldsALongRail_AndAnUnsteadyOneDoesNot()
        {
            Assert.Greater(Held(Difficulty.Normal, Good, 120f), 90f, "good");
            Assert.That(Held(Difficulty.Normal, Decent, 120f), Is.InRange(65f, 90f), "decent");
            Assert.Less(Held(Difficulty.Normal, Poor, 120f), 50f, "poor");
            Assert.Greater(Held(Difficulty.Normal, Poor, 12f), 95f, "anyone holds a short one");
        }

        [Test]
        public void OnHard_ItTakesAGoodOne()
        {
            Assert.That(Held(Difficulty.Hard, Good, 120f), Is.InRange(65f, 95f), "good");
            Assert.That(Held(Difficulty.Hard, Decent, 120f), Is.InRange(25f, 60f), "decent");
            Assert.Less(Held(Difficulty.Hard, Poor, 120f), 25f, "poor");
        }

        [Test]
        public void EveryDifficulty_IsAStepHarderThanTheOneBefore()
        {
            Assert.Greater(Held(Difficulty.Normal, Decent, 120f), Held(Difficulty.Hard, Decent, 120f) + 15f, "Hard, 120 m");
            Assert.Greater(Held(Difficulty.Hard, Decent, 120f), Held(Difficulty.Extreme, Decent, 120f) + 15f, "Extreme, 120 m");
            Assert.Greater(Held(Difficulty.Normal, Good, 250f), Held(Difficulty.Hard, Good, 250f) + 10f, "Hard, 250 m");
            Assert.Greater(Held(Difficulty.Hard, Good, 250f), Held(Difficulty.Extreme, Good, 250f) + 10f, "Extreme, 250 m");
            Assert.Greater(Held(Difficulty.Extreme, Good, 120f), 45f, "but a short one can be held");
            Assert.Greater(Held(Difficulty.Extreme, Good, 250f), 10f, "and now and then a whole one");
        }

        [Test]
        public void AWholeSuperRail_IsAFeat_AndCanBeDone()
        {
            Assert.Greater(Held(Difficulty.Normal, Good, 250f), 70f, "good on Normal");
            Assert.That(Held(Difficulty.Normal, Decent, 250f), Is.InRange(10f, 45f), "decent on Normal");
            Assert.Greater(Held(Difficulty.Hard, Good, 250f), 20f, "good on Hard");
        }

        [Test]
        public void HoppingHelps_WindHurts_AndABikeIsNoWorse()
        {
            Assert.Greater(Held(Difficulty.Normal, Decent, 250f, hopEvery: 4f), Held(Difficulty.Normal, Decent, 250f) + 8f, "hopping");
            float calm = Held(Difficulty.Normal, Decent, 120f), gust = Held(Difficulty.Normal, Decent, 120f, wind: 1f);
            Assert.Less(gust, calm - 5f, "a gust is felt");
            Assert.Greater(gust, 25f, "and can be ridden through");
            Assert.Greater(Held(Difficulty.Normal, Decent, 250f, bike: true), Held(Difficulty.Normal, Decent, 250f) - 5f, "a bike");
        }

        [Test]
        public void Boxes_AreHeldByEveryone()
        {
            Assert.Greater(Held(Difficulty.Normal, Poor, 24f, scale: GrindTilt.BoxScale), 95f);
            Assert.Greater(Held(Difficulty.Hard, Poor, 24f, scale: GrindTilt.BoxScale), 90f);
            Assert.AreEqual(GrindTilt.BoxScale, GrindTilt.ScaleOf(RailType.Bench, false));
            Assert.AreEqual(GrindTilt.CableScale, GrindTilt.ScaleOf(RailType.Cable, true));
            Assert.AreEqual(GrindTilt.CableScale, GrindTilt.ScaleOf(RailType.CabinRidge, false));
            Assert.AreEqual(1f, GrindTilt.ScaleOf(RailType.PipeRail, false));
        }

        [Test]
        public void SteeringPushesTheOtherWay_AndBeatsAnyTiltCaughtInTime()
        {
            foreach (Difficulty difficulty in Tilting)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int saved = 0;
                    for (int roll = 0; roll < 64; roll++)
                    {
                        var tilt = new GrindTilt();
                        tilt.Start(GrindTilt.FeelOf(difficulty), 1f, 0f, (roll % 4) / 4f, (roll / 4 % 4) / 4f, (roll / 16) / 4f);
                        for (int i = 0; i < 60; i++) tilt.Step(tilt.Value * 3f, 80f, 1f / 60f, false, false, 0f);   // past the settling
                        for (int i = 0; i < 120 && tilt.Value * side < 0.6f; i++) tilt.Step(-side, 80f, 1f / 60f, false, false, 0f);
                        Assert.GreaterOrEqual(tilt.Value * side, 0.6f, "pushed over that far");
                        bool fell = false;
                        for (int i = 0; i < 60 && !fell && tilt.Value * side > 0f; i++) fell = tilt.Step(side, 80f, 1f / 60f, false, false, 0f);
                        if (!fell) saved++;
                    }
                    // (they come to it still pushing the wrong way: a tenth of a second is gone before the right one bites)
                    Assert.GreaterOrEqual(saved, difficulty == Difficulty.Normal ? 64 : difficulty == Difficulty.Hard ? 60 : 50, difficulty + " side " + side);
                }
            }
        }

        [Test]
        public void WindToTheRight_LeansRight_ATurnToTheRight_ThrowsLeft()
        {
            var tilt = new GrindTilt();
            tilt.Start(GrindTilt.Normal, 0f, 0f, 0f, 0f, 0f);
            for (int i = 0; i < 30; i++) tilt.Step(0f, 60f, 1f / 60f, false, false, 1f);
            Assert.AreEqual(-0.25f, tilt.Value, 0.01f, "half a second of a full gust");

            // A bend with nothing else going on: all of it is felt, and not in one frame
            var still = new GrindTilt.Feel(0f, 0f, 0f, 2.4f, 0.3f, 0.35f, 0.6f, 0.9f);
            tilt.Start(still, 1f, 0f, 0f, 0f, 0f);
            tilt.Kink(10f, 0f);
            Assert.AreEqual(0f, tilt.Value, "not yet");
            tilt.Step(0f, 60f, 1f / 60f, false, false, 0f);
            Assert.That(tilt.Value, Is.InRange(0.005f, 0.06f), "to the left, +, and little by little");
            for (int i = 0; i < 90; i++) tilt.Step(0f, 60f, 1f / 60f, false, false, 0f);
            Assert.AreEqual(0.3f, tilt.Value, 1e-3f, "all of it");
        }

        [Test]
        public void ACrookedLanding_StartsTilted_ASquareOneDoesNot()
        {
            GrindTilt.Feel feel = GrindTilt.Hard;
            Assert.AreEqual(0f, GrindTilt.StartTilt(0f, 0f, false, false, feel), 1e-6f);
            Assert.Less(GrindTilt.StartTilt(0.9f, 0f, false, false, feel), -0.2f, "too far right leans right");
            Assert.Greater(GrindTilt.StartTilt(0f, -50f, false, false, feel), 0.2f, "still turned left leans left");
            Assert.AreEqual(0f, GrindTilt.StartTilt(0f, 180f, false, false, feel), 1e-6f, "switch is along the rail");
            Assert.AreEqual(GrindTilt.StartSpun, Math.Abs(GrindTilt.StartTilt(0f, 0f, true, false, feel)), 1e-6f);
            for (float across = -1f; across <= 1f; across += 0.25f)
            {
                for (float turned = -180f; turned <= 180f; turned += 15f)
                {
                    Assert.LessOrEqual(Math.Abs(GrindTilt.StartTilt(across, turned, true, true, GrindTilt.Normal)), GrindTilt.Normal.MostStart);
                }
            }
        }

        [Test]
        public void AHopLanded_SettlesTheBoardAndRestsTheLegs()
        {
            var tilt = new GrindTilt();
            tilt.Start(GrindTilt.Normal, 1f, 0.3f, 0.2f, 0.4f, 0.6f);
            for (int i = 0; i < 200; i++) Assert.IsFalse(tilt.Step(2f * tilt.Value, 60f, 1f / 60f, false, false, 0f));
            float value = tilt.Value, tired = tilt.Tiredness;
            tilt.Landed();
            Assert.AreEqual(value * 0.5f, tilt.Value, 1e-6f);
            Assert.AreEqual(tired * 0.4f, tilt.Tiredness, 1e-6f);

            // The next one, at once, is worth nothing
            value = tilt.Value;
            tilt.Landed();
            Assert.AreEqual(value, tilt.Value);
        }

        [Test]
        public void ALongHitch_DoesNotThrowTheRider()
        {
            var tilt = new GrindTilt();
            tilt.Start(GrindTilt.Hard, 1f, 0.1f, 0.1f, 0.5f, 0.9f);
            Assert.IsFalse(tilt.Step(0f, 80f, 5f, false, false, 0f));
            Assert.Less(Math.Abs(tilt.Value), 0.45f);
        }

        [Test]
        public void HardAndExtremeWreck_AndNotSomeoneFightingIt()
        {
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Easy, 1f, 0f, 110f));
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Normal, 1f, 0f, 110f));
            Assert.IsTrue(GrindFallRules.Wrecks(Difficulty.Hard, 1f, 0f, 70f), "hands off");
            Assert.IsTrue(GrindFallRules.Wrecks(Difficulty.Hard, 1f, -1f, 70f), "pushing the wrong way");
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Hard, 1f, 0.8f, 70f), "fighting it");
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Hard, -1f, -0.8f, 70f), "to the other side");
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Hard, 1f, 0.8f, 119f), "fighting it at speed");
            Assert.IsTrue(GrindFallRules.Wrecks(Difficulty.Hard, 1f, 0.8f, 121f), "flat out");
            Assert.IsTrue(GrindFallRules.Wrecks(Difficulty.Extreme, 1f, 0f, 70f), "hands off on Extreme");
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Extreme, 1f, 0.8f, 90f), "fighting it on Extreme");
            Assert.IsTrue(GrindFallRules.Wrecks(Difficulty.Extreme, 1f, 0.8f, 96f), "flat out comes sooner on Extreme");
            Assert.IsFalse(GrindFallRules.Wrecks(Difficulty.Hard, 1f, 0f, 15f), "at walking pace nobody does");
            Assert.AreEqual(-1, GrindFallRules.Side(1f), "a lean to the left falls to the left");
            Assert.AreEqual(1, GrindFallRules.Side(-1f));
        }

        [Test]
        public void HoppingOnAndOn_WithNoSteering_HoldsNoLongRail()
        {
            foreach (Difficulty difficulty in Tilting)
            foreach (float every in new[] { 0.3f, 0.4f, 0.55f, 0.8f, 1.2f })
            {
                Assert.Less(Held(difficulty, Decent, 250f, hopEvery: every, handsOff: true), 12f, difficulty + ", a hop every " + every + " s");
            }
        }
    }
}
