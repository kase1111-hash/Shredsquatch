using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The ghost on the ice river. The tape has how far down the slope it was and nothing of which way: like its place across, that
    /// is made to suit the rider who races it. It rides on the ice with a rider on top, going over the holes, and on the
    /// bed with one under it. Where the rider goes over to the other way it does too, but fading out on the one and in on the
    /// other, and never through the ice.
    /// </summary>
    public partial class GhostRace
    {
        // Ice no further over the bed than this is on the banks' slope: either floor will do there (m)
        private const float LowIce = 2f;

        // Seconds to fade out, and to fade in again on the other level
        private const float LevelFade = 0.3f;

        private bool _onIce;                    // it is on top of the ice
        private float _levelPresence = 1f;      // how much of it there is, between the levels

        // Put down afresh: on the right level at once
        private void SnapLevel()
        {
            _onIce = RideLevels.RiderWay == RiverLevel.Top;
            _levelPresence = 1f;
        }

        // Once a frame, at its new place
        private void StepLevel(float dt)
        {
            bool ice = RideLevels.TryIce(_terrain, _at.x, _at.z, out float rise) && rise > LowIce;
            bool top = RideLevels.RiderWay == RiverLevel.Top;
            if (!ice)
            {
                // Beside the ice and off its lower end there is one floor only: it rides or drops on to it like anybody. Down on the
                // ramp it is on its way in, wherever the rider is
                _onIce = top && RideLevels.WayAt(_terrain, _at.x, _at.y, _at.z) != RiverLevel.Under;
                _levelPresence = Mathf.MoveTowards(_levelPresence, 1f, dt / LevelFade);
                return;
            }
            if (top == _onIce)
            {
                _levelPresence = Mathf.MoveTowards(_levelPresence, 1f, dt / LevelFade);
                return;
            }

            _levelPresence = Mathf.MoveTowards(_levelPresence, 0f, dt / LevelFade);
            if (_levelPresence > 0f) return;
            _onIce = top;
            _rode = false;      // not a jump of twelve metres: it begins again on the other floor
        }

        // The snow or the ice it rides on at (x, z)
        private bool TryItsSnow(float x, float z, out float y)
        {
            return RideLevels.TryDrawnOn(_terrain, _onIce ? RiverLevel.Top : RiverLevel.Under, x, z, out y);
        }
    }
}
