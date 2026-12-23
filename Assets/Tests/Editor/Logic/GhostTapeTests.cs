using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A run's pace: recorded as it is ridden, kept as text, and read back as it was.</summary>
    [TestFixture]
    public class GhostTapeTests
    {
        /// <summary>A run ridden at 60 frames a second: its speed (m/s) at each moment.</summary>
        internal static GhostTape Ride(double seconds, Func<double, double> speed, double frame = 1.0 / 60.0)
        {
            var recorder = new GhostRecorder();
            double metres = 0.0, time = 0.0;
            while (time < seconds)
            {
                time += frame;
                metres += speed(time) * frame;
                recorder.Add(time, metres);
            }
            return recorder.Finish(GameMode.Standard);
        }

        private static double Rolling(double t) => Math.Max(0.0, 18.0 + 11.0 * Math.Sin(t * 0.21) + 6.0 * Math.Sin(t * 1.7));

        [Test]
        public void Recorder_IsRightToAFewCentimetres_WhateverTheFrames()
        {
            foreach (double frame in new[] { 1.0 / 144.0, 1.0 / 60.0, 1.0 / 23.0, 0.21 })
            {
                var recorder = new GhostRecorder();
                double metres = 0.0, time = 0.0;
                var times = new System.Collections.Generic.List<(double, double)>();
                while (time < 200.0)
                {
                    time += frame;
                    metres += Rolling(time) * frame;
                    recorder.Add(time, metres);
                    times.Add((time, metres));
                }
                GhostTape tape = recorder.Finish(GameMode.Standard);
                Assert.AreEqual(metres, tape.Metres, 0.051);
                Assert.AreEqual(time, tape.Seconds, 0.0006);
                foreach ((double t, double m) in times) Assert.AreEqual(m, tape.DistanceAt(t), 0.35, "at " + t + " s, frames of " + frame);
            }
        }

        [Test]
        public void Distance_NeverFalls_AndNeverJerks()
        {
            GhostTape tape = Ride(300.0, t => Rolling(t) * Math.Min(1.0, Math.Max(0.0, Math.Abs(t % 40.0 - 20.0) < 17.0 ? 1.0 : 20.0 - Math.Abs(t % 40.0 - 20.0) - 1.0)));
            double last = 0.0, lastSpeed = tape.SpeedAt(0.0);
            for (double t = 0.0; t < tape.Seconds - 0.01; t += 1.0 / 60.0)
            {
                double now = tape.DistanceAt(t);
                Assert.GreaterOrEqual(now, last - 1e-9, "at " + t);
                double speed = tape.SpeedAt(t);
                Assert.LessOrEqual(Math.Abs(speed - lastSpeed), 2.0, "the speed jumped at " + t);
                last = now;
                lastSpeed = speed;
            }
            Assert.AreEqual(tape.Metres, tape.DistanceAt(tape.Seconds + 1000.0));
            Assert.AreEqual(0.0, tape.SpeedAt(tape.Seconds + 1.0));
            Assert.AreEqual(0.0, tape.DistanceAt(-1.0));
        }

        [Test]
        public void Time_IsWhereTheDistanceWasReached()
        {
            GhostTape tape = Ride(120.0, Rolling);
            for (double t = 1.0; t < 119.0; t += 0.37)
            {
                Assert.AreEqual(t, tape.TimeAt(tape.DistanceAt(t)), 0.01);
            }
            Assert.AreEqual(0.0, tape.TimeAt(0.0));
            Assert.AreEqual(0.0, tape.TimeAt(-3.0));
            Assert.IsTrue(double.IsPositiveInfinity(tape.TimeAt(tape.Metres + 0.1)));

            // Standing still: the time it first got there
            GhostTape waiting = Ride(30.0, t => t < 10.0 || t > 20.0 ? 10.0 : 0.0);
            Assert.AreEqual(9.8, waiting.TimeAt(98.0), 0.1);
            Assert.AreEqual(20.2, waiting.TimeAt(102.0), 0.4);
        }

        [Test]
        public void Recorder_KeepsTheFurthest_AndStopsAtATeleport()
        {
            var recorder = new GhostRecorder();
            recorder.Add(1.0, 20.0);
            recorder.Add(2.0, 12.0);    // put back up the slope
            recorder.Add(3.0, 25.0);
            recorder.Add(3.0, 26.0);    // no time has passed
            recorder.Add(4.0, double.NaN);
            GhostTape tape = recorder.Finish(GameMode.Ghost);
            Assert.AreEqual(25.0, tape.Metres);
            Assert.AreEqual(3.0, tape.Seconds);
            Assert.AreEqual(20.0, tape.DistanceAt(2.0), 0.05);
            Assert.AreEqual(GameMode.Ghost, tape.Mode);

            recorder.Add(5.0, 5000.0);  // put down kilometres away: from here on it is no ride
            recorder.Add(6.0, 5020.0);
            Assert.AreEqual(25.0, recorder.Finish(GameMode.Standard).Metres);

            recorder.Reset();
            Assert.AreEqual(1, recorder.Marks);
            Assert.IsNull(recorder.Finish(GameMode.Standard), "a run that went nowhere");
        }

        [Test]
        public void TwoHours_FitInTheBrowsersStore_AndComeBackTheSame()
        {
            var random = new Random(5);
            double jitter = 0.0;
            GhostTape tape = Ride(7200.0, t =>
            {
                jitter += (random.NextDouble() - 0.5) * 0.6 - jitter * 0.02;
                return Math.Max(0.0, Rolling(t) + jitter);
            }, 1.0 / 30.0);

            string text = Convert.ToBase64String(GhostCodec.Encode(tape));
            Assert.LessOrEqual(text.Length, 24 * 1024, "two hours of tape");

            Assert.IsTrue(GhostCodec.TryDecode(Convert.FromBase64String(text), out GhostTape back));
            Assert.AreEqual(tape.Count, back.Count);
            Assert.AreEqual(tape.Seconds, back.Seconds);
            Assert.AreEqual(tape.Metres, back.Metres);
            Assert.AreEqual(tape.Mode, back.Mode);
            for (int i = 0; i < tape.Count; i++) Assert.AreEqual(tape.Mark(i), back.Mark(i));
        }

        [Test]
        public void DamagedTapes_AreNoTapes()
        {
            byte[] good = GhostCodec.Encode(Ride(40.0, Rolling));
            Assert.IsTrue(GhostCodec.TryDecode(good, out _));

            Assert.IsFalse(GhostCodec.TryDecode(null, out GhostTape none));
            Assert.IsNull(none);
            for (int length = 0; length < good.Length; length++)
            {
                var cut = new byte[length];
                Array.Copy(good, cut, length);
                Assert.IsFalse(GhostCodec.TryDecode(cut, out _), "cut to " + length);
            }
            for (int i = 0; i < good.Length; i++)
            {
                var flipped = (byte[])good.Clone();
                flipped[i] ^= 0x10;
                Assert.IsFalse(GhostCodec.TryDecode(flipped, out _), "byte " + i);
            }
            var longer = new byte[good.Length + 1];
            Array.Copy(good, longer, good.Length);
            Assert.IsFalse(GhostCodec.TryDecode(longer, out _));
        }

        [Test]
        public void BetterRun_IsTheFurther_ThenTheQuicker()
        {
            GhostTape slow = Ride(100.0, t => 10.0), quick = Ride(50.0, t => 20.0), far = Ride(130.0, t => 10.0);
            Assert.IsTrue(slow.Beats(null));
            Assert.IsTrue(far.Beats(quick));
            Assert.IsFalse(quick.Beats(far));
            Assert.IsTrue(quick.Beats(slow), "as far in less time");
            Assert.IsFalse(slow.Beats(quick));
            Assert.IsFalse(slow.Beats(slow));
        }

        [Test]
        public void FinishedRuns_AreComparedByTime_WhereverOnTheMatTheyEnded()
        {
            // The mat at the coffee counter is 24 m long: a touch further on along it is no better run
            GhostTape quick = Ride(5000.0, t => 20.0), slower = Ride(5030.1, t => 19.9), further = Ride(5001.0, t => 20.0);
            Assert.AreEqual(100000.0, quick.Metres, 1.0);
            Assert.That(slower.Metres - quick.Metres, Is.InRange(50.0, 200.0));
            slower = Ride((quick.Metres + 12.0) / 19.9, t => 19.9);
            Assert.AreEqual(12.0, slower.Metres - quick.Metres, 1.0);
            Assert.IsTrue(quick.Beats(slower), "12 m short of it and 25 s quicker");
            Assert.IsFalse(slower.Beats(quick));

            // As quick all the way: the further one after all
            Assert.IsTrue(further.Beats(quick));
            Assert.IsFalse(quick.Beats(further));

            // Really further is better, however slow
            GhostTape on = Ride((quick.Metres + 40.0) / 15.0, t => 15.0);
            Assert.IsTrue(on.Beats(quick));
            Assert.IsFalse(quick.Beats(on));
        }

        [Test]
        public void ShortRuns_AreNotAllAsFar()
        {
            // 30 m of a finished run is nothing; of a spill at the top it is most of it
            GhostTape spill = Ride(1.0, t => 20.0), longer = Ride(4.0, t => 11.0);
            Assert.IsTrue(longer.Beats(spill));
            Assert.IsFalse(spill.Beats(longer));
            Assert.AreEqual(30.0, Ride(400.0, t => 20.0).SameEnd);
        }
    }
}
