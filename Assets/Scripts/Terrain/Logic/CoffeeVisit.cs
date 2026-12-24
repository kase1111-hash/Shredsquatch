using System;
using Shredsquatch.Core;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// One coffee to a visit: remembers which lodge sold the last one, so the mat there sells no second, and the
    /// next lodge's does. A new run may buy at the same lodge again: its count of coffees has gone back
    /// below what it was at that sale, and any sale since would be the one remembered. Engine-free.
    /// </summary>
    public sealed class CoffeeVisit
    {
        private int _cycle, _lane, _coffees;

        /// <summary>True when the lodge at course (x, z) has not sold this run a coffee yet.</summary>
        public bool MaySell(double x, double z, RunStats run)
        {
            if (run == null) return false;
            return _coffees == 0 || run.Coffees < _coffees || CourseMap.CycleOf(z) != _cycle || LaneOf(x) != _lane;
        }

        /// <summary>What the lodge at course (x, z) answered: only a sale is remembered.</summary>
        public void Note(double x, double z, CoffeeSale sale, RunStats run)
        {
            if (run == null || (sale != CoffeeSale.Sold && sale != CoffeeSale.SoldAndDone)) return;
            _cycle = CourseMap.CycleOf(z);
            _lane = LaneOf(x);
            _coffees = run.Coffees;
        }

        public void Forget()
        {
            _coffees = 0;
        }

        /// <summary>Write down where this run's last coffee was sold, if it has had one.</summary>
        public void Keep(KeptRun kept, RunStats run)
        {
            bool sold = _coffees > 0 && run != null && run.Coffees >= _coffees;
            kept.CoffeeCycle = sold ? _cycle : -1;
            kept.CoffeeLane = sold ? _lane : 0;
        }

        /// <summary>A kept run is ridden on: the lodge that sold its last coffee sells it no second one.</summary>
        public void Restore(KeptRun kept)
        {
            _cycle = kept.CoffeeCycle;
            _lane = kept.CoffeeLane;
            _coffees = kept.CoffeeCycle >= 0 ? kept.Stats.Coffees : 0;
        }

        private static int LaneOf(double x) => (int)Math.Round(CourseMap.LodgeLane(x) / CourseMap.LodgeLanePitch);
    }
}
