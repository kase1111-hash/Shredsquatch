namespace Shredsquatch.Audio
{
    /// <summary>
    /// When the chase has the music. A hunter that settles in close behind (on Hard it always does) would
    /// otherwise keep its track on for the rest of the run, and the dusk's and the night's would never be
    /// heard. So it comes on as the Sasquatch closes in, plays for a while and gives the day its music back;
    /// then it has to rest before it may start again, unless the beast is right behind, when it always
    /// plays. The heartbeat and the growls tell of the danger in between. GameAudioDirector keeps one and
    /// steps it every frame of the ride. Engine-free.
    /// </summary>
    public sealed class ChaseMusicRule
    {
        /// <summary>Closer than this (m) it comes on, once it has rested; closer than the second it is on whatever else.</summary>
        public const float CloseGap = 200f, RightBehindGap = 60f;

        /// <summary>Farther than this (m) it goes off.</summary>
        public const float FarGap = 300f;

        /// <summary>It has played its part after this long (s), and leaves off then or as soon as the beast is this far back again (m): a little past RightBehindGap, so that it does not flap there.</summary>
        public const float PlaySeconds = 40f, LeaveOffGap = 75f;

        /// <summary>Seconds of the day's music before it may come on again.</summary>
        public const float RestSeconds = 60f;

        private float _played, _rest;

        /// <summary>The chase has the music.</summary>
        public bool On { get; private set; }

        /// <summary>A new run, or another Sasquatch.</summary>
        public void Reset()
        {
            On = false;
            _played = _rest = 0f;
        }

        /// <summary>One frame of the ride. active: a Sasquatch is hunting; distance: how far behind (m). True while the chase has the music.</summary>
        public bool Tick(float dt, bool active, float distance)
        {
            if (!(dt > 0f)) dt = 0f;
            if (On)
            {
                _played += dt;
                if (active && distance <= FarGap && (_played < PlaySeconds || distance <= LeaveOffGap)) return true;
                On = false;
                _rest = RestSeconds;
                return false;
            }

            if (_rest > 0f) _rest -= dt;
            if (!active || !(distance < (_rest > 0f ? RightBehindGap : CloseGap))) return false;
            On = true;
            _played = 0f;
            return true;
        }
    }
}
