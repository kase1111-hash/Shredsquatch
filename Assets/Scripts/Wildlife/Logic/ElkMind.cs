namespace Shredsquatch.Wildlife
{
    /// <summary>What a herd's mind has to tell the rest of the game after a step (at most one thing).</summary>
    public enum ElkNews
    {
        None,
        Alerted,    // heads up: the herd starts watching the rider (once per herd)
        Scattered   // the herd breaks and runs (once per herd)
    }

    /// <summary>
    /// One elk herd's mind: grazing until the rider comes within ElkRules.WatchRange, watching it
    /// go by (back to grazing once it is well past), and scattering when the rider comes within
    /// ElkRules.ScatterRange, the Sasquatch within ElkRules.SasquatchRange, or a throw hits an
    /// elk or lands near one. A scattered herd never settles again; it runs until it is gone.
    /// Each piece of news is told once per herd, however often the herd looks up.
    /// </summary>
    public sealed class ElkMind
    {
        private float _calm;

        public ElkState State { get; private set; } = ElkState.Grazing;

        /// <summary>HerdAlerted has been told for this herd.</summary>
        public bool AlertTold { get; private set; }

        /// <summary>HerdScattered has been told for this herd.</summary>
        public bool ScatterTold { get; private set; }

        /// <summary>A new herd: grazing, nothing told.</summary>
        public void Reset()
        {
            State = ElkState.Grazing;
            AlertTold = false;
            ScatterTold = false;
            _calm = 0f;
        }

        /// <summary>
        /// One step of dt seconds with the rider riderDistance metres from the nearest elk and the
        /// Sasquatch sasquatchDistance (float.MaxValue while it is not out). Returns the news to tell.
        /// </summary>
        public ElkNews Sense(float dt, float riderDistance, float sasquatchDistance)
        {
            if (State == ElkState.Fleeing || State == ElkState.Gone) return ElkNews.None;
            if (ElkRules.Scatters(riderDistance, sasquatchDistance)) return Startle();

            if (riderDistance <= ElkRules.WatchRange)
            {
                _calm = 0f;
                if (State == ElkState.Watching) return ElkNews.None;

                State = ElkState.Watching;
                if (AlertTold) return ElkNews.None;
                AlertTold = true;
                return ElkNews.Alerted;
            }

            if (State != ElkState.Watching) return ElkNews.None;

            // Well past and gone on: heads back down, a while after
            if (riderDistance > ElkRules.CalmRange) _calm += dt;
            else _calm = 0f;

            if (_calm >= ElkRules.CalmSeconds)
            {
                State = ElkState.Grazing;
                _calm = 0f;
            }
            return ElkNews.None;
        }

        /// <summary>Something scared the herd (a hit, a near miss, a script): it breaks and runs. Returns the news to tell.</summary>
        public ElkNews Startle()
        {
            if (State == ElkState.Fleeing || State == ElkState.Gone) return ElkNews.None;

            State = ElkState.Fleeing;
            if (ScatterTold) return ElkNews.None;
            ScatterTold = true;
            return ElkNews.Scattered;
        }

        /// <summary>The herd has left the slope.</summary>
        public void Leave()
        {
            State = ElkState.Gone;
        }
    }
}
