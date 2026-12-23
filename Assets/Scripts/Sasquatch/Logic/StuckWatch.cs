using System;

namespace Shredsquatch.Sasquatch
{
    /// <summary>
    /// Notices a Sasquatch that has gone wrong (a position that is not a number, hanging over or sunk
    /// under the snow, or making no headway toward the rider while it should be running) so that
    /// SasquatchAI can put it back on the snow behind the rider. Plain state, one per Sasquatch.
    /// </summary>
    public sealed class StuckWatch
    {
        /// <summary>s after a spawn or a move before it may judge (the spawn's own settling).</summary>
        public const float Grace = 3f;

        /// <summary>m: further than this from the snow, above or below, is wrong.</summary>
        public const float OffGround = 25f;

        /// <summary>s the headway is measured over.</summary>
        public const float Window = 4f;

        /// <summary>Headway under this share of what its pace should have covered over the window is stuck.</summary>
        public const float MinShare = 0.25f;

        /// <summary>m/s: below this expected pace (stunned, repelled to a crawl) headway is not judged.</summary>
        public const float MinPace = 5f;

        /// <summary>m: it is never put back closer to the rider than this (course gap), unless a ChaseTuning says otherwise.</summary>
        public const float MinPutBackGap = 250f;

        private float _since;
        private float _window;
        private float _expected;
        private float _headway;

        /// <summary>Start afresh (on a spawn, a respawn and after a put-back).</summary>
        public void Restart()
        {
            _since = 0f; _window = 0f; _expected = 0f; _headway = 0f;
        }

        /// <summary>
        /// One frame. x, y, z: its position; groundY: the snow's height under it; moved: course
        /// metres it closed on the rider this frame (its z change); pace: m/s it is heading for
        /// (0 while stunned). Returns true when it should be put back; the watch then restarts.
        /// </summary>
        public bool Tick(float dt, float x, float y, float z, float groundY, float moved, float pace)
        {
            if (!(dt > 0f)) return false;
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(y) || float.IsInfinity(z))
            {
                Restart();
                return true;
            }
            _since += dt;
            if (_since < Grace) return false;
            if (!float.IsNaN(groundY) && MathF.Abs(y - groundY) > OffGround)
            {
                Restart();
                return true;
            }
            if (pace >= MinPace)
            {
                _window += dt; _expected += pace * dt; _headway += moved;
                if (_window >= Window)
                {
                    bool stuck = _headway < _expected * MinShare;
                    _window = 0f; _expected = 0f; _headway = 0f;
                    if (stuck) { Restart(); return true; }
                }
            }
            else
            {
                _window = 0f; _expected = 0f; _headway = 0f;
            }
            return false;
        }

        /// <summary>The course gap (m) to put it back at: the gap it had, but never under the tuning's PutBackGap (Normal's when none is given) nor at or past EscapeGap.</summary>
        public static float PutBackGap(float gap, ChaseTuning tuning = null)
        {
            float least = (tuning ?? ChaseTuning.Normal).PutBackGap;
            if (float.IsNaN(gap) || gap < least) return least;
            float most = ChaseRules.EscapeGap - 50f;
            return gap > most ? most : gap;
        }
    }
}
