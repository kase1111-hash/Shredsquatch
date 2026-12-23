using System;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// When the bike shop speaks up. A rider without the bike is spoken to once on each visit to a lodge,
    /// the first time they come over the mat, however often they ride back on to it. Anybody who stops on
    /// the mat has come to the shop: a rider who owns the bike is only ever asked then. Once it has spoken,
    /// it says no more until the rider has been off the mat.
    /// Engine-free.
    /// </summary>
    public sealed class BikeShopVisit
    {
        /// <summary>Slower than this (km/h)...</summary>
        public const float StopKmh = 8f;

        /// <summary>...for this long (s) is stopping at the shop.</summary>
        public const float StopSeconds = 0.6f;

        private int _run, _cycle, _lane;
        private bool _spoken;
        private float _still;
        private bool _asked;

        /// <summary>
        /// One step with the rider on the snow on the mat of the lodge at course (x, z). run: which run
        /// this is (any number that is another for the next). True when the shop has something to say now.
        /// </summary>
        public bool Step(double x, double z, int run, bool owned, float kmh, float dt)
        {
            _still = kmh < StopKmh ? _still + Math.Max(0f, dt) : 0f;
            if (_asked) return false;
            bool stopped = _still >= StopSeconds;
            if (owned)
            {
                _asked = stopped;
                return stopped;
            }

            int cycle = CourseMap.CycleOf(z), lane = (int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch);
            if (!stopped && _spoken && run == _run && cycle == _cycle && lane == _lane) return false;
            _spoken = true;
            _run = run;
            _cycle = cycle;
            _lane = lane;
            _asked = true;
            return true;
        }

        /// <summary>The rider has left the mat.</summary>
        public void Leave()
        {
            _still = 0f;
            _asked = false;
        }

        public void Forget()
        {
            Leave();
            _spoken = false;
        }
    }
}
