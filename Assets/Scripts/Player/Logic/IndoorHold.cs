namespace Shredsquatch.Player
{
    /// <summary>
    /// "Indoors, and for a while after": true from the first step inside a building until the rider has
    /// been out of it for a set time, so a gap between two zones or a step out of a doorway does not
    /// count as leaving. The chase, the boulders and the gusts each wait on one. Engine-free.
    /// </summary>
    public sealed class IndoorHold
    {
        private readonly float _after;
        private float _outside;

        /// <summary>after: seconds outside before it lets go.</summary>
        public IndoorHold(float after)
        {
            _after = after;
        }

        public bool Held { get; private set; }

        /// <summary>One frame: returns Held.</summary>
        public bool Step(bool indoors, float dt)
        {
            if (indoors)
            {
                Held = true;
                _outside = 0f;
            }
            else if (Held)
            {
                if (dt > 0f) _outside += dt;
                if (_outside >= _after) Held = false;
            }
            return Held;
        }

        public void Reset()
        {
            Held = false;
            _outside = 0f;
        }
    }
}
