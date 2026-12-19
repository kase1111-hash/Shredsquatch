using System;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Audio
{
    /// <summary>
    /// The chased bear's breathing: a huff every 0.6-1.0 s from the moment it breaks into a run
    /// until the chase ends (tagged, or it got away), quicker and louder the closer the rider is,
    /// and held back while its roar or its stumble is heard. Engine-free: GameAudioDirector feeds
    /// it the wildlife news, the time (Time.time, so nothing runs on under the pause menu) and the
    /// rider's distance, stops it once the bear is no longer chased (StillChased), and plays the
    /// huffs it asks for.
    /// </summary>
    public sealed class BearPanting
    {
        public const float SlowInterval = 1f;       // s between huffs with the rider far behind...
        public const float FastInterval = 0.6f;     // ... and with the rider about to tag it
        public const float QuietVolume = 0.35f;     // far behind (the source's roll-off does the rest)
        public const float LoudVolume = 1f;
        public const float FarDistance = 90f;       // m: further than this is as quiet and slow as it gets
        public const float NearDistance = 6f;       // m: about to be tagged
        public const float RoarHold = 1.1f;         // s: the startle roar is heard out first
        public const float StumbleHold = 0.9f;      // ... and the oof and the thump of a stumble

        private bool _running;
        private float _nextAt;

        /// <summary>True while a chase is on and the bear is breathing.</summary>
        public bool IsRunning => _running;

        /// <summary>
        /// A piece of wildlife news: the bear breaking into a run starts the breathing, a
        /// stumble holds it for a moment, a tag or its getting away ends it. Other news changes nothing.
        /// </summary>
        public void Heard(WildlifeMoment moment, float time)
        {
            switch (moment)
            {
                case WildlifeMoment.BearAppeared:
                    _running = true;
                    _nextAt = time + RoarHold;
                    break;
                case WildlifeMoment.BearStumbled:
                    if (_running) _nextAt = Math.Max(_nextAt, time + StumbleHold);
                    break;
                case WildlifeMoment.BearTagged:
                case WildlifeMoment.BearGotAway:
                    _running = false;
                    break;
            }
        }

        /// <summary>The chase is over some other way: the bear is gone, the run ended, the menu.</summary>
        public void Stop()
        {
            _running = false;
        }

        /// <summary>
        /// Every frame of a run: true when a huff is due now, with its volume (0..1); the next one
        /// is then scheduled by how close the rider is.
        /// </summary>
        public bool Update(float time, float distance, out float volume)
        {
            volume = 0f;
            if (!_running || time < _nextAt) return false;

            float closeness = Closeness(distance);
            _nextAt = time + Interval(closeness);
            volume = Volume(closeness);
            return true;
        }

        /// <summary>True for the news that ends a chase.</summary>
        public static bool Ends(WildlifeMoment moment)
        {
            return moment == WildlifeMoment.BearTagged || moment == WildlifeMoment.BearGotAway;
        }

        /// <summary>
        /// Every frame: whether the bear being followed is still chased. It must be on the slope
        /// (bears are pooled: put away, not destroyed) and the game must still have a chase on
        /// (WildlifeDirector.Bear.Active). A chase can end with no news: a scripted bear put in
        /// the chased one's place is the same bear, back on the slope at once, waiting quietly
        /// until it startles.
        /// </summary>
        public static bool StillChased(bool onSlope, bool chaseOn)
        {
            return onSlope && chaseOn;
        }

        /// <summary>0 with the rider at FarDistance or further, 1 at NearDistance or closer.</summary>
        public static float Closeness(float distance)
        {
            if (float.IsNaN(distance)) return 0f;
            return Math.Clamp((FarDistance - distance) / (FarDistance - NearDistance), 0f, 1f);
        }

        /// <summary>Seconds to the next huff at a closeness (0..1).</summary>
        public static float Interval(float closeness)
        {
            return SlowInterval + (FastInterval - SlowInterval) * Math.Clamp(closeness, 0f, 1f);
        }

        /// <summary>A huff's volume at a closeness (0..1).</summary>
        public static float Volume(float closeness)
        {
            return QuietVolume + (LoudVolume - QuietVolume) * Math.Clamp(closeness, 0f, 1f);
        }
    }
}
