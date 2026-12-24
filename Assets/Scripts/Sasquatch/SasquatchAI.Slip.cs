using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Toys;

namespace Shredsquatch.Sasquatch
{
    /// <summary>The Sasquatch over something slippery (PeelDirector): it spins and staggers as after a snowball, for no points.</summary>
    public partial class SasquatchAI
    {
        private float _slippedAt = float.NegativeInfinity;
        private int _slipSide = 1;

        /// <summary>
        /// It trod on something slippery: the same daze as a snowball's, with the same rest after it, and round twice at the
        /// start of it. False (and nothing happens) in a leap, off the hunt, or dazed or shaking off a daze.
        /// </summary>
        public bool Slip()
        {
            if (IsLeaping || !Stun(StunSeconds)) return false;
            _slippedAt = Time.time;
            _slipSide = -_slipSide;
            return true;
        }

        /// <summary>Degrees its body has spun round on the spot beyond the way it faces, + clockwise from above; 0 but for a moment after a slip.</summary>
        public float SlipYaw => IsStunned
            ? SlipRules.Skid(Time.time - _slippedAt, SlipRules.SasquatchSeconds, SlipRules.SasquatchTurns, _slipSide)
            : 0f;
    }
}
