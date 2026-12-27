namespace Shredsquatch.Progression
{
    /// <summary>
    /// A close call: the Sasquatch was near enough for the meter to pulse red, and the rider got away from it to
    /// where the meter is calm. A gap it leaves by itself, holding back on Easy, is nobody's escape. Engine-free.
    /// </summary>
    public sealed class CloseCallWatch
    {
        /// <summary>m: nearer than this the meter pulses red, further than that the rider is out of it.</summary>
        public const float Near = 150f, Away = 300f;

        private bool _near;

        /// <summary>One frame: how far it is, and whether it holds back (SasquatchAI.IsLeashed). True once, as the rider gets away.</summary>
        public bool Step(float distance, bool leashed)
        {
            if (distance < Near)
            {
                _near = true;
                return false;
            }
            if (leashed) _near = false;
            if (!_near || !(distance > Away)) return false;
            _near = false;
            return true;
        }

        /// <summary>A new run, or another Sasquatch.</summary>
        public void Clear() => _near = false;
    }
}
