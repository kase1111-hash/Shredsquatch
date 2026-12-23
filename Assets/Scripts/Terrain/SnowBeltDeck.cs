using UnityEngine;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// Marks the deck of a snow belt (SnowBeltSolid): the physics speeds up a board that is on it (SnowBeltRules), and
    /// the skiers and the animals of the mountain count it as snow. It holds nothing but which belt it is.
    /// </summary>
    public class SnowBeltDeck : MonoBehaviour
    {
        /// <summary>The way the belt runs, flat (degrees, + to the right).</summary>
        public float AxisYaw => transform.eulerAngles.y;

        /// <summary>The belt, as SnowBeltLayout has it.</summary>
        public SnowBelt Belt { get; set; }
    }
}
