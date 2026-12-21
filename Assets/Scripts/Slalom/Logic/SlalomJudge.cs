using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Slalom
{
    /// <summary>
    /// Judges one slalom course from the rider's feet, frame by frame. Armed (Idle) it waits for
    /// the rider to cross the start line within StartHalfWidth of the run's centre; running, each
    /// gate is judged where the step between two frames crosses its line (so no gate is skipped at
    /// any speed): within GateHalfWidth + PassTolerance (3.5 m) of its centre it pays GatePoints
    /// plus StreakStep for every gate before it in an unbroken streak, else it is missed and the
    /// streak starts over. The finish pays the clean bonus (every gate) and the time bonus (TimeStep
    /// for every TimeSlice under par, capped, with at least TimeBonusMinPassed gates). Riding wide
    /// for over a second, back uphill or a jump in position abandons the course; a crash does not.
    /// Allocation-free.
    /// </summary>
    public sealed class SlalomJudge
    {
        public const int GatePoints = 150, StreakStep = 25, CleanBonus = 1500, TimeStep = 100, TimeBonusCap = 1000, TimeBonusMinPassed = 8;
        public const double TimeSlice = 0.5, StartHalfWidth = 20, AbandonHalfWidth = 30, AbandonSeconds = 1, ClimbBack = 5, Teleport = 40;

        private double _furthestZ;
        private double _wideFor;
        private int _gatePoints;

        /// <summary>Where the judge is with its course.</summary>
        public SlalomState State { get; private set; }

        /// <summary>The course being judged; null before Begin.</summary>
        public SlalomCourse Course { get; private set; }

        /// <summary>The next gate to judge, 0 to 10.</summary>
        public int NextGate { get; private set; }

        /// <summary>Gates passed so far.</summary>
        public int Passed { get; private set; }

        /// <summary>Gates missed so far.</summary>
        public int Missed { get; private set; }

        /// <summary>Gates passed in a row up to now (0 after a miss).</summary>
        public int Streak { get; private set; }

        /// <summary>Seconds since the start line (the course time once Finished).</summary>
        public double Seconds { get; private set; }

        /// <summary>The score: valid once Finished.</summary>
        public SlalomResult Result { get; private set; }

        /// <summary>Arm for a course: Idle until the rider crosses its start line within +-20 m of the centre.</summary>
        public void Begin(SlalomCourse course)
        {
            Reset();
            Course = course;
        }

        /// <summary>Forget the course and every count.</summary>
        public void Reset()
        {
            Course = null;
            State = SlalomState.Idle;
            NextGate = 0;
            Passed = 0;
            Missed = 0;
            Streak = 0;
            Seconds = 0;
            Result = default;
            _furthestZ = double.NegativeInfinity;
            _wideFor = 0;
            _gatePoints = 0;
        }

        /// <summary>
        /// One step of the rider's feet from (x0, z0) to (x1, z1) over dt seconds. Appends what
        /// happened, in order, to events (which may be null).
        /// </summary>
        public void Step(double x0, double z0, double x1, double z1, double dt, List<SlalomEvent> events)
        {
            if (Course == null || double.IsNaN(x0) || double.IsNaN(z0) || double.IsNaN(x1) || double.IsNaN(z1)) return;
            if (!(dt >= 0)) dt = 0;

            if (State == SlalomState.Idle)
            {
                double start = Course.StartZ;
                if (!(z0 < start && z1 >= start) || Math.Abs(z1 - z0) > Teleport) return;
                double xs = Lerp(x0, x1, (start - z0) / (z1 - z0));
                if (Math.Abs(xs - Course.CentreX(start)) > StartHalfWidth) return;

                State = SlalomState.Running;
                Seconds = (z1 - start) / (z1 - z0) * dt;
                _furthestZ = z1;
                Add(events, SlalomEventKind.Started, -1, 0);
                JudgeGates(x0, z0, x1, z1, dt, events);
                return;
            }

            if (State != SlalomState.Running) return;

            Seconds += dt;

            // Leaving: a jump in position, back uphill, or wide of the run for too long
            bool wide = Math.Abs(x1 - Course.CentreX(z1)) > AbandonHalfWidth;
            _wideFor = wide ? _wideFor + dt : 0;
            if (Math.Abs(z1 - z0) > Teleport || z1 < _furthestZ - ClimbBack || _wideFor > AbandonSeconds)
            {
                State = SlalomState.Abandoned;
                Add(events, SlalomEventKind.Abandoned, -1, 0);
                return;
            }
            if (z1 > _furthestZ) _furthestZ = z1;

            JudgeGates(x0, z0, x1, z1, dt, events);
        }

        private void JudgeGates(double x0, double z0, double x1, double z1, double dt, List<SlalomEvent> events)
        {
            if (!(z1 > z0)) return;

            while (NextGate < SlalomCourse.Gates)
            {
                double gz = Course.GateZ(NextGate);
                if (!(gz > z0 && gz <= z1)) break;

                double x = Lerp(x0, x1, (gz - z0) / (z1 - z0));
                if (Math.Abs(x - Course.GateX(NextGate)) <= SlalomLayout.GateHalfWidth + SlalomLayout.PassTolerance)
                {
                    int points = GatePoints + StreakStep * Streak;
                    Streak++;
                    Passed++;
                    _gatePoints += points;
                    Add(events, SlalomEventKind.GatePassed, NextGate, points);
                }
                else
                {
                    Streak = 0;
                    Missed++;
                    Add(events, SlalomEventKind.GateMissed, NextGate, 0);
                }
                NextGate++;
            }

            double finish = Course.FinishZ;
            if (!(finish > z0 && finish <= z1)) return;

            // Gates still ahead of the finish were ridden round
            while (NextGate < SlalomCourse.Gates)
            {
                Streak = 0;
                Missed++;
                Add(events, SlalomEventKind.GateMissed, NextGate, 0);
                NextGate++;
            }

            Seconds = Math.Max(0, Seconds - (z1 - finish) / (z1 - z0) * dt);
            Result = Score(Passed, Missed, Seconds, Course.ParSeconds, _gatePoints);
            State = SlalomState.Finished;
            Add(events, SlalomEventKind.Finished, -1, 0);
        }

        /// <summary>The score of a finished course: the gate points as paid, the clean bonus and the time bonus.</summary>
        public static SlalomResult Score(int passed, int missed, double seconds, double parSeconds, int gatePoints)
        {
            int timeBonus = 0;
            if (passed >= TimeBonusMinPassed)
            {
                double under = Math.Max(0, parSeconds - seconds);
                timeBonus = (int)Math.Min(TimeBonusCap, TimeStep * Math.Floor(under / TimeSlice + 1e-9));
            }

            return new SlalomResult
            {
                Gates = SlalomCourse.Gates,
                Passed = passed,
                Missed = missed,
                Seconds = seconds,
                ParSeconds = parSeconds,
                GatePoints = gatePoints,
                CleanBonus = passed == SlalomCourse.Gates ? CleanBonus : 0,
                TimeBonus = timeBonus
            };
        }

        private static void Add(List<SlalomEvent> events, SlalomEventKind kind, int gate, int points)
        {
            events?.Add(new SlalomEvent { Kind = kind, Gate = gate, Points = points });
        }

        private static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }
    }
}
