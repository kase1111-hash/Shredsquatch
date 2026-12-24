using System.Collections.Generic;
using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Swings the strands of HairArt as the head moves. A plain object, owned and stepped by whoever wears the
    /// hair, as HatBounce is for the hat; the sums are in Logic/HairSpring.
    /// </summary>
    public sealed class HairSwing
    {
        /// <summary>One transform for each of the style's strands, in their order. Where they are now is where they rest.</summary>
        public HairSwing(IReadOnlyList<Transform> strands, IReadOnlyList<Shredsquatch.Art.HairStrand> of)
        {
        }

        /// <summary>One frame, once the head and the torso are where they will be drawn. No time moves nothing.</summary>
        public void Step(Transform head, Transform torso, float dt)
        {
        }

        /// <summary>Knock it, in metres a second (a new style shown in the menu).</summary>
        public void Kick(float speed)
        {
        }

        /// <summary>The head has been put somewhere else: it hangs still.</summary>
        public void Reset()
        {
        }
    }
}
