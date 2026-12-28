using System;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.UI;

namespace Shredsquatch.Modes
{
    /// <summary>The rider, and where they are, as the avalanche's wall of snow has to know them.</summary>
    public struct FrontRider
    {
        /// <summary>Down the course (m), and how far the run has come (km).</summary>
        public double Z;
        public float Km;

        /// <summary>Tumbling, lying or getting up.</summary>
        public bool Down;

        /// <summary>In a building: the wall stops at it, and comes on again as the Sasquatch does after one.</summary>
        public bool Indoors;

        /// <summary>In a tunnel, under the river's ice or down a crevasse: it goes over them, and waits.</summary>
        public bool Covered;

        /// <summary>The course's grade under the wall, and what the ground does to its pace there (ChaseRules.Footing; 0 reads as 1).</summary>
        public float Grade;
        public float Footing;
    }

    /// <summary>
    /// Avalanche Mode's wall of snow, which takes the Sasquatch's place on all but Easy: where it is down the course,
    /// when it breaks loose and when it has the rider. It comes where the Sasquatch would and at the Sasquatch's pace
    /// for the difficulty, but it never tires and is never shaken off: a rider who pulls away has it at Farthest behind
    /// them and no further. z is course z (m, downhill). Engine-free.
    /// </summary>
    public sealed class AvalancheFront
    {
        /// <summary>m: with no more than this between them it is over the rider.</summary>
        public const float Reach = 2.5f;

        /// <summary>m: a rider who was put back up the hill by more than this in one frame takes the wall with them.</summary>
        public const double PutBack = 3.0;

        // How fast it finds its pace, 1/s
        private const float Quickens = 1.4f;

        private readonly IndoorHold _building = new IndoorHold(LodgeVisit.GraceSeconds);
        private ChaseTuning _tuning = ChaseTuning.Normal;
        private float _farthest = Farthest(Difficulty.Normal);
        private double _riderZ;
        private float _speed;

        /// <summary>The furthest it is ever behind the rider (m).</summary>
        public static float Farthest(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Hard: return 300f;
                case Difficulty.Extreme: return 220f;
                default: return 500f;
            }
        }

        /// <summary>It is on its way.</summary>
        public bool Active { get; private set; }

        /// <summary>It broke loose in the last step.</summary>
        public bool Broke { get; private set; }

        /// <summary>It has the rider: nothing moves it any more.</summary>
        public bool Caught { get; private set; }

        /// <summary>It waits for a rider who is where no snow comes, and nothing of it is to be seen or heard there.</summary>
        public bool Held { get; private set; }

        /// <summary>Down the course (m), and the metres from it to the rider.</summary>
        public double Z { get; private set; }
        public float Gap { get; private set; } = float.MaxValue;

        /// <summary>m/s down the course.</summary>
        public float Speed => Active && !Held && !Caught ? _speed : 0f;

        /// <summary>The gaps at which it is near, as the HUD's meter has them.</summary>
        public ChaseGaps Gaps { get; private set; } = ChaseGaps.Normal;

        /// <summary>How close it is, from 0 at the meter's danger to 1 right behind: what the fog and the flying snow go by.</summary>
        public float Near => Active && !Held ? Gaps.DangerOf(Gap) : 0f;

        /// <summary>So near that the boulders ahead of it are done: the snow itself is what comes past now.</summary>
        public bool IsClose => Active && Gap < Gaps.Pulse;

        /// <summary>A new run.</summary>
        public void Reset(Difficulty difficulty)
        {
            _tuning = ChaseTuning.For(difficulty);
            _farthest = Farthest(difficulty);
            Gaps = ChaseGaps.For(difficulty);
            _building.Reset();
            Active = Broke = Caught = Held = false;
            Gap = float.MaxValue;
            Z = 0.0;
            _speed = 0f;
        }

        /// <summary>One frame: it breaks loose, comes on, waits or has the rider.</summary>
        public void Step(float dt, in FrontRider rider)
        {
            Broke = false;
            if (Caught || double.IsNaN(rider.Z)) return;

            if (!Active)
            {
                _riderZ = rider.Z;
                if (!(rider.Km >= _tuning.SpawnKm) || rider.Indoors || rider.Covered) return;
                Come(rider, _tuning.FirstGap);
                Broke = true;
                return;
            }

            // Picked up out of a hole or a corner and stood further up: that is no way into the wall
            double moved = rider.Z - _riderZ;
            if (moved < -PutBack) Z += moved;
            _riderZ = rider.Z;

            bool wasIndoors = _building.Held;
            bool indoors = _building.Step(rider.Indoors, dt);
            Held = indoors || rider.Covered;
            if (Held)
            {
                Z = rider.Z - Gap;
                _speed = 0f;
                return;
            }
            if (wasIndoors) Put(rider.Z, Math.Max(_tuning.LodgeMinGap, Math.Min(_tuning.LodgeMaxGap, Gap)));

            float pace = ChaseRules.Pace(rider.Km, 0, Gap, rider.Down, rider.Grade, _tuning) * (rider.Footing > 0f ? rider.Footing : 1f);
            if (dt > 0f)
            {
                _speed = _speed <= 0f ? pace : _speed + (pace - _speed) * (1f - MathF.Exp(-Quickens * dt));
                Z += _speed * (double)dt;
            }
            Put(rider.Z, (float)(rider.Z - Z));
            if (Gap <= Reach) Caught = true;
        }

        /// <summary>The rider rides on after standing still for something (the curling): it is no nearer than this.</summary>
        public void HoldAtLeast(float gap)
        {
            if (Active && !Caught && Gap < gap) Put(_riderZ, gap);
        }

        /// <summary>What a kept run has to know of it: the chase's own fields, for there is never more than one chaser.</summary>
        public void Keep(KeptRun run)
        {
            run.Hunted = run.HuntActive = Active;
            run.HuntGap = Active ? Gap : 0f;
            run.HuntGeneration = run.HuntEscapes = run.HuntGiveUps = 0;
        }

        /// <summary>A kept run is ridden on: it comes on from where it was, though not from right behind.</summary>
        public void Restore(KeptRun run, double riderZ, float km)
        {
            if (!run.Hunted || !run.HuntActive) return;
            Come(new FrontRider { Z = riderZ, Km = km }, ChaseCycle.RideOnGap(run.HuntGap, _tuning));
        }

        private void Come(in FrontRider rider, float gap)
        {
            Active = true;
            _riderZ = rider.Z;
            Put(rider.Z, gap);
            _speed = ChaseRules.Pace(rider.Km, 0, Gap, false, rider.Grade, _tuning);
        }

        private void Put(double riderZ, float gap)
        {
            Gap = Math.Max(0f, Math.Min(_farthest, gap));
            Z = riderZ - Gap;
        }
    }
}
