using System;

namespace Shredsquatch.Sleighs
{
    public enum SleighStage
    {
        /// <summary>Everybody is in, and they wait for a rider to come by.</summary>
        Waiting,
        Going,
        /// <summary>The ride is over, or something stands in the way.</summary>
        Standing
    }

    /// <summary>One sleigh's ride down its line: when it sets out, how fast it goes, and where it pulls up. No engine.</summary>
    public sealed class SleighDrive
    {
        /// <summary>People are out to see the hill, at a trot; Santa has a night's work, at a gallop (m/s).</summary>
        public const float RideSpeed = 5.2f, SantaSpeed = 9f;

        /// <summary>A dog team's lope (m/s).</summary>
        public const float DogSpeed = 8.5f;

        /// <summary>How they gather speed and lose it (m/s²).</summary>
        public const float SetOff = 1.6f, PullUp = 2.2f;

        /// <summary>They set out with a rider this near above them (m).</summary>
        public const float RideWakes = 170f, SantaWakes = 210f;

        /// <summary>The driver has a look down the hill this often (s).</summary>
        private const float LookSeconds = 0.25f;

        private readonly SleighPath _path = new SleighPath();
        private float _nextLook;

        public SleighPath Path => _path;
        public SleighRide Ride { get; private set; }
        public SleighStage Stage { get; private set; }

        /// <summary>The sleigh's middle: where it is on the course, and how fast it goes along its line (m/s).</summary>
        public double Z { get; private set; }
        public double X => _path.X(Z);
        public float Speed { get; private set; }
        public int Pairs { get; private set; }

        /// <summary>Its first noses and its very end, on the course.</summary>
        public double FrontZ => _path.Along(Z, SleighShape.Of(Ride.Kind).Front(Pairs));
        public double TailZ => _path.Along(Z, -SleighShape.Of(Ride.Kind).Back);

        /// <summary>As fast as this ride goes with nothing in its way.</summary>
        public float Pace => Ride.Santa ? SantaSpeed : Ride.Dogs ? DogSpeed : RideSpeed;

        /// <summary>Ready to go at its start, or further down the ride: at z.</summary>
        public void Begin(in SleighRide ride, int pairs, double z)
        {
            Ride = ride;
            Pairs = pairs;
            Stage = SleighStage.Waiting;
            Speed = 0f;
            Z = Math.Max(ride.StartZ, Math.Min(ride.EndZ, z));
            _nextLook = 0f;
            _path.Begin(ride);
        }

        /// <summary>One frame. riderZ: where on the course the rider is; sight: what stands on the slope.</summary>
        public void Step(float dt, double riderZ, ISleighSight sight)
        {
            if (!(dt > 0f)) return;
            if (Stage == SleighStage.Waiting)
            {
                if (Z - riderZ > (Ride.Santa ? SantaWakes : RideWakes)) return;
                Stage = SleighStage.Going;
            }

            _nextLook -= dt;
            if (_nextLook <= 0f)
            {
                _nextLook = LookSeconds;
                if (sight != null) _path.Look(sight, FrontZ, TailZ);
            }

            // As fast as still stops in time
            double left = _path.StopZ - FrontZ;
            float wanted = left <= 0.05 ? 0f : (float)Math.Min(Pace, Math.Sqrt(2 * PullUp * left));
            Speed = wanted < Speed ? Math.Max(wanted, Speed - 2f * PullUp * dt) : Math.Min(wanted, Speed + SetOff * dt);
            if (Speed < 0.05f && wanted <= 0.5f) Speed = 0f;
            Stage = Speed <= 0f && wanted <= 0.5f ? SleighStage.Standing : SleighStage.Going;
            Z = _path.Along(Z, Speed * dt);
        }
    }
}
