using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The engine-free simulations when the world moves back under a long run: two rides down the
    /// same stretch of the course, one of them with the world moving half way, meet the same boulders
    /// and vehicles at the same places on the course, and a line in the snow goes on unbroken.
    /// </summary>
    [TestFixture]
    public class WorldMoveSimTests
    {
        private const int Seed = 42;
        private const float Dt = 1f / 60f;

        // Out at 4 to 8 km a float is good to half a millimetre, so once the world has moved the two
        // rides round each step differently by up to that much; before it they are the same to the bit
        private const double PerStep = 0.5e-3;

        // Each thing in one ride and its place on the course against the same thing in the other. One
        // may vanish a few steps before the other does, as either crosses the line where it is let go:
        // a thing that keeps the rider's pace drifts over that line slowly.
        private sealed class Compare
        {
            private readonly Dictionary<int, double[]> _still = new Dictionary<int, double[]>();
            private readonly Dictionary<int, double[]> _moved = new Dictionary<int, double[]>();
            private readonly Dictionary<int, int> _alone = new Dictionary<int, int>();
            private readonly List<string> _stillEvents = new List<string>();
            private readonly List<string> _movedEvents = new List<string>();

            private int _since;

            public int Met { get; private set; }

            public void Still(int id, double x, double courseZ) => _still[id] = new[] { x, courseZ };
            public void Moved(int id, double x, double courseZ) => _moved[id] = new[] { x, courseZ };
            public void StillEvent(string what) => _stillEvents.Add(what);
            public void MovedEvent(string what) => _movedEvents.Add(what);

            public void EndStep(int step, bool hasMoved)
            {
                if (hasMoved) _since++;
                double near = _since * PerStep;
                foreach (KeyValuePair<int, double[]> pair in _still)
                {
                    if (!_moved.TryGetValue(pair.Key, out double[] other))
                    {
                        Alone(pair.Key, step);
                        continue;
                    }
                    Met++;
                    Assert.AreEqual(pair.Value[0], other[0], near, "x of " + pair.Key + " at step " + step);
                    Assert.AreEqual(pair.Value[1], other[1], near, "course z of " + pair.Key + " at step " + step);
                }
                foreach (int id in _moved.Keys)
                {
                    if (!_still.ContainsKey(id)) Alone(id, step);
                }
                _still.Clear();
                _moved.Clear();
            }

            private void Alone(int id, int step)
            {
                _alone.TryGetValue(id, out int steps);
                _alone[id] = steps + 1;
                Assert.LessOrEqual(steps + 1, 10, id + " is in one ride only at step " + step);
            }

            public void End()
            {
                CollectionAssert.AreEqual(_stillEvents, _movedEvents, "what met the rider, and how");
            }
        }

        private static AvalancheRider Rider(double x, double courseZ, double origin, float speed)
        {
            return new AvalancheRider { X = (float)x, Z = (float)(courseZ - origin), Speed = speed, Altitude = 0f, Vulnerable = true };
        }

        [Test]
        public void TheRockfall_IsTheSame_WhenTheWorldMovesMidway()
        {
            const int cycle = 15;     // past 100 km
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle);
            Assert.Greater(start, 100000.0);
            double before = CourseOriginMath.OffsetZFor(start) - CourseOriginMath.Step;
            double after = before + CourseOriginMath.Step;

            var still = new RockfallSim(7, Seed);
            var moved = new RockfallSim(7, Seed);
            still.SetOrigin(before);
            moved.SetOrigin(before);

            var compare = new Compare();
            double origin = before, first = before;
            double x = CourseMap.GullyCentreX(Seed, cycle, 0, start + RockfallSim.StartInto);
            int seen = 0, seenAfter = 0;
            for (int step = 0; step < 1900; step++)
            {
                double z = start + step * 20.0 * Dt;
                if (origin == before && moved.Boulders.Count > 0 && step > 700)
                {
                    float was = moved.Boulders[0].Z;
                    origin = after;
                    moved.SetOrigin(origin);
                    Assert.AreEqual(was - (float)CourseOriginMath.Step, moved.Boulders[0].Z, 1e-3f, "a boulder in the world moves with it");
                }

                still.Step(Dt, Rider(x, z, before, 20f));
                moved.Step(Dt, Rider(x, z, origin, 20f));

                foreach (RockfallBoulder b in still.Boulders) compare.Still(b.Id, b.X, b.Z + before);
                foreach (RockfallBoulder b in moved.Boulders) compare.Moved(b.Id, b.X, b.Z + origin);
                foreach (BoulderEvent e in still.Events) compare.StillEvent(e.Id + " " + e.Outcome);
                foreach (BoulderEvent e in moved.Events) compare.MovedEvent(e.Id + " " + e.Outcome);
                compare.EndStep(step, origin != first);
                seen += still.Spawned.Count;
                if (origin == after) seenAfter += moved.Spawned.Count;
            }
            compare.End();
            Assert.Greater(compare.Met, 100);
            Assert.AreEqual(after, origin, "the world moved on the way");
            Assert.Greater(seen, 2, "boulders fell");
            Assert.Greater(seenAfter, 0, "and went on falling after the move");
        }

        [Test]
        public void TheTraffic_IsTheSame_WhenTheWorldMovesMidway()
        {
            const int cycle = 15;
            double start = CourseMap.SectionStart(CourseSection.Town, cycle);
            Assert.Greater(start, 100000.0);
            double before = CourseOriginMath.OffsetZFor(start) - CourseOriginMath.Step;
            double after = before + CourseOriginMath.Step;

            var still = new TrafficSim(17, Seed) { Fog = 120 };
            var moved = new TrafficSim(17, Seed) { Fog = 120 };
            still.SetOrigin(before);
            moved.SetOrigin(before);

            var compare = new Compare();
            double origin = before, first = before;
            double x = TownLayout.StreetCentreX(Seed, cycle, 1) + 9;
            var ids = new HashSet<int>();
            int idsAtMove = 0;
            for (int step = 0; step < 3600; step++)
            {
                double z = start + step * 18.0 * Dt;
                if (step == 1500)
                {
                    Assert.Greater(moved.Vehicles.Count, 0, "something is driving when the world moves");
                    origin = after;
                    moved.SetOrigin(origin);
                    idsAtMove = ids.Count;
                }

                still.Step(Dt, 5000 + step * Dt, Rider(x, z, before, 18f));
                moved.Step(Dt, 5000 + step * Dt, Rider(x, z, origin, 18f));

                foreach (TownVehicle b in still.Vehicles) compare.Still(b.Id, b.X, b.Z + before);
                foreach (TownVehicle b in moved.Vehicles)
                {
                    compare.Moved(b.Id, b.X, b.Z + origin);
                    ids.Add(b.Id);
                }
                foreach (VehicleEvent e in still.Events) compare.StillEvent(e.Id + " " + e.Kind + " " + e.Outcome);
                foreach (VehicleEvent e in moved.Events) compare.MovedEvent(e.Id + " " + e.Kind + " " + e.Outcome);
                compare.EndStep(step, origin != first);
            }
            compare.End();
            Assert.Greater(compare.Met, 100);
            Assert.Greater(idsAtMove, 0);
            Assert.Greater(ids.Count, idsAtMove, "new vehicles go on joining after the move");
        }

        [Test]
        public void TheAvalanche_IsTheSame_WhenTheWorldMovesMidway()
        {
            var still = new AvalancheSim(5);
            var moved = new AvalancheSim(5);
            var compare = new Compare();
            double origin = 0.0, first = 0.0;
            int seen = 0;
            for (int step = 0; step < 3600; step++)
            {
                double z = 3000.0 + step * 25.0 * Dt;
                if (origin == 0.0 && z > CourseOriginMath.ShiftAt && moved.Boulders.Count > 0)
                {
                    origin = CourseOriginMath.Step;
                    moved.Shift(-(float)CourseOriginMath.Step);
                }

                still.Step(Dt, Rider(0, z, 0.0, 25f), 5f);
                moved.Step(Dt, Rider(0, z, origin, 25f), 5f);

                foreach (Boulder b in still.Boulders) compare.Still(b.Id, b.X, b.Z);
                foreach (Boulder b in moved.Boulders) compare.Moved(b.Id, b.X, b.Z + origin);
                foreach (BoulderEvent e in still.Events) compare.StillEvent(e.Id + " " + e.Outcome);
                foreach (BoulderEvent e in moved.Events) compare.MovedEvent(e.Id + " " + e.Outcome);
                compare.EndStep(step, origin != first);
                if (origin > 0.0) seen += moved.Spawned.Count;
            }
            compare.End();
            Assert.Greater(compare.Met, 100);
            Assert.Greater(origin, 0.0, "the world moved on the way");
            Assert.Greater(seen, 0, "waves went on coming after the move");
        }

        [Test]
        public void ALineInTheSnow_GoesOnUnbroken()
        {
            var still = new TrackPen();
            var moved = new TrackPen();
            double origin = 0.0;
            int laid = 0;
            float lastZ = float.NaN;
            for (int step = 0; step < 400; step++)
            {
                if (step == 203)
                {
                    origin = CourseOriginMath.Step;
                    moved.Shift(0f, -(float)origin);
                }
                double z = 4300.0 + step * 0.25;
                float heading = 0.4f * (float)Math.Sin(step * 0.05);
                float x = 2f * (float)Math.Sin(step * 0.03);

                PenStep a = still.Move(x, (float)z, heading, true, 0f);
                PenStep b = moved.Move(x, (float)(z - origin), heading, true, 0f);
                Assert.AreEqual(a, b, "step " + step);
                Assert.AreNotEqual(PenStep.Restarted, b, "the move is no teleport");
                Assert.AreEqual(still.Distance, moved.Distance, 0.01f);
                if (b != PenStep.Laid) continue;

                Assert.AreEqual(still.Count, moved.Count);
                for (int k = 0; k < moved.Count; k++)
                {
                    still.Section(k, out float ax, out float az, out _, out _);
                    moved.Section(k, out float bx, out float bz, out _, out _);
                    Assert.AreEqual(ax, bx, 0.01f);
                    Assert.AreEqual(az, bz + origin, 0.01, "step " + step);
                    lastZ = bz;
                    laid++;
                }
            }
            Assert.Greater(laid, 40);
            Assert.Less(lastZ, 400f, "the line's end is where the world is now");
        }
    }
}
