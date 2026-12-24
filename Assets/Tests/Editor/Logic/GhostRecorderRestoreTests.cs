using System;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The pace of a run that was cut off and ridden on: one tape, as if nothing had happened.</summary>
    [TestFixture]
    public class GhostRecorderRestoreTests
    {
        private const double Frame = 1.0 / 60.0;

        private static double Speed(double t) => 15.0 + 9.0 * Math.Sin(t * 0.3);

        // Rides on to a moment from (time, metres), which move along
        private static void Ride(GhostRecorder recorder, double until, ref double time, ref double metres)
        {
            while (time < until)
            {
                time += Frame;
                metres += Speed(time) * Frame;
                recorder.Add(time, metres);
            }
        }

        private static GhostTape ThroughTheStore(GhostTape tape)
        {
            string text = Convert.ToBase64String(GhostCodec.Encode(tape));
            Assert.IsTrue(GhostCodec.TryDecode(Convert.FromBase64String(text), out GhostTape read));
            return read;
        }

        [Test]
        public void CutOffTwice_TheTapeIsTheSame()
        {
            var whole = new GhostRecorder();
            double time = 0.0, metres = 0.0;
            Ride(whole, 900.0, ref time, ref metres);
            GhostTape expected = whole.Finish(GameMode.Standard);

            var first = new GhostRecorder();
            time = metres = 0.0;
            Ride(first, 211.3, ref time, ref metres);
            var second = new GhostRecorder();
            second.Restore(ThroughTheStore(first.Finish(GameMode.Standard)));
            Ride(second, 640.017, ref time, ref metres);
            var third = new GhostRecorder();
            third.Restore(ThroughTheStore(second.Finish(GameMode.Standard)));
            Ride(third, 900.0, ref time, ref metres);
            GhostTape actual = third.Finish(GameMode.Standard);

            Assert.AreEqual(expected.Count, actual.Count);
            Assert.AreEqual(expected.Seconds, actual.Seconds, 0.0015);
            Assert.AreEqual(expected.Metres, actual.Metres, 0.11);
            for (int i = 0; i < expected.Count; i++) Assert.AreEqual(expected.Mark(i), actual.Mark(i), 1, "mark " + i);
        }

        [Test]
        public void PutDownALittleUpTheHill_TheTapeWaits_AndGoesOn()
        {
            var recorder = new GhostRecorder();
            double time = 0.0, metres = 0.0;
            Ride(recorder, 100.0, ref time, ref metres);
            double furthest = metres;
            GhostTape tape = recorder.Finish(GameMode.Standard);
            recorder.Restore(tape);

            metres -= 60.0;
            double back = time;
            Ride(recorder, 130.0, ref time, ref metres);
            GhostTape after = recorder.Finish(GameMode.Standard);
            Assert.AreEqual(metres, after.Metres, 0.06);
            Assert.AreEqual(furthest, after.DistanceAt(back + 1.0), 0.2, "no further until it gets there again");
        }

        [Test]
        public void WithoutATape_TheRunHasNone()
        {
            var recorder = new GhostRecorder();
            recorder.Restore(null);
            double time = 300.0, metres = 400.0;
            Ride(recorder, 400.0, ref time, ref metres);
            Assert.IsNull(recorder.Finish(GameMode.Standard));

            recorder.Reset();
            time = metres = 0.0;
            Ride(recorder, 10.0, ref time, ref metres);
            Assert.IsNotNull(recorder.Finish(GameMode.Standard), "the next run has");
        }

        [Test]
        public void ALongTape_Fits()
        {
            var marks = new int[GhostRecorder.MaxMarks];
            for (int i = 0; i < marks.Length; i++) marks[i] = i * 90;
            var tape = new GhostTape(GameMode.Standard, marks, marks.Length, (marks.Length - 1) * 500L, marks[marks.Length - 1]);
            var recorder = new GhostRecorder();
            recorder.Restore(tape);
            Assert.AreEqual(marks.Length, recorder.Marks);
            GhostTape back = recorder.Finish(GameMode.Standard);
            Assert.AreEqual(tape.Metres, back.Metres);
            Assert.AreEqual(tape.Mark(50000), back.Mark(50000));
        }
    }
}
