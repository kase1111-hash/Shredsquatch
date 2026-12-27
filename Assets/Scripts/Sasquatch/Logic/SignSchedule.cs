namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// When a run gives its signs of the Sasquatch before the first one comes: a roar from far up the slope at a
    /// fifth of the way to it and a nearer one at three fifths, and a line of giant footprints across the snow
    /// ahead of the rider a little before each. Every sign comes once a run. Plain state, fed the run's distance.
    /// </summary>
    public sealed class SignSchedule
    {
        /// <summary>How many signs a run gives.</summary>
        public const int Count = 2;

        /// <summary>How far each stands on the way to the first Sasquatch (ChaseTuning.SpawnKm).</summary>
        public const float FarShare = 0.2f, NearShare = 0.6f;

        /// <summary>km before its roar that a sign's footprints may be laid: the snow there may be no place for them at first.</summary>
        public const float PrintsAheadKm = 0.15f;

        /// <summary>km before its roar from which its footprints are laid however far aside the rider is heading.</summary>
        public const float LastPrintsKm = 0.06f;

        /// <summary>km past its place from which a sign is left out: the rider did not ride here (a kept run ridden on).</summary>
        public const float MissedKm = 0.3f;

        private int _next;
        private bool _printed;

        /// <summary>The sign to come: 0 the far one, 1 the near one, Count when both are behind.</summary>
        public int Next => _next;

        /// <summary>The run's distance (km) at which a sign's roar is heard.</summary>
        public static float RoarKm(int sign, float spawnKm) => spawnKm * (sign == 0 ? FarShare : NearShare);

        /// <summary>A run starts.</summary>
        public void Reset()
        {
            _next = 0;
            _printed = false;
        }

        /// <summary>A kept run is ridden on at km: what lies behind it is not given again.</summary>
        public void Continue(float km, float spawnKm)
        {
            Reset();
            while (_next < Count && km >= RoarKm(_next, spawnKm)) _next++;
        }

        /// <summary>The next sign's footprints may be laid now (NotePrints once they are).</summary>
        public bool WantsPrints(float km, float spawnKm)
        {
            if (_next >= Count || _printed) return false;
            float roar = RoarKm(_next, spawnKm);
            return km >= roar - PrintsAheadKm && km < roar;
        }

        /// <summary>Its footprints wait no longer for a rider to come out of a turn (SignAim.Settled).</summary>
        public bool LastPrints(float km, float spawnKm) => _next < Count && km >= RoarKm(_next, spawnKm) - LastPrintsKm;

        /// <summary>The next sign's footprints are in the snow.</summary>
        public void NotePrints() { _printed = true; }

        /// <summary>The sign whose roar is heard now, or -1. Each is given once.</summary>
        public int Roar(float km, float spawnKm)
        {
            while (_next < Count && km >= RoarKm(_next, spawnKm))
            {
                int sign = _next++;
                _printed = false;
                if (km < RoarKm(sign, spawnKm) + MissedKm) return sign;
            }
            return -1;
        }
    }
}
