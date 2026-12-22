using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Swings a hat's pom-pom and braids as the head moves. A plain object, owned and stepped by
    /// whoever wears the hat. For now both hang still.
    /// </summary>
    public sealed class HatBounce
    {
        private readonly Transform _pom;
        private readonly Transform _ties;

        /// <summary>Either may be null: not every hat has both. Where they are now is where they rest.</summary>
        public HatBounce(Transform pom, Transform ties)
        {
            _pom = pom;
            _ties = ties;
        }

        /// <summary>Whether there is anything to swing.</summary>
        public bool Any => _pom != null || _ties != null;

        /// <summary>One frame, once the head is where it will be drawn. No time (a paused game) moves nothing.</summary>
        public void Step(Transform head, float dt)
        {
        }

        /// <summary>A knock, in metres a second: a landing, a hat just put on in the menu.</summary>
        public void Kick(float speed)
        {
        }

        /// <summary>At rest again, and what the head does next is no movement (a new run, a respawn).</summary>
        public void Reset()
        {
        }
    }
}
