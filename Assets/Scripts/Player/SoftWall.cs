using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A wall or a vault nobody can be hurt on (a snow tunnel's sides, the underside of the river's ice): however hard it
    /// is met the rider runs along it, on the snow and in the air, and it costs no speed (WallRules.Bank). It is never
    /// ground to stand on where it is steeper than 45 degrees.
    /// A marker: it holds nothing. Put it on the collider's object or a parent, on the Ground layer and untagged. What a
    /// rider rides on (a tunnel's banks, up to 40 degrees) belongs in a collider of its own without it.
    /// </summary>
    public class SoftWall : MonoBehaviour
    {
        /// <summary>True when a collider is one, or part of one.</summary>
        public static bool Is(Collider solid) => solid != null && solid.GetComponentInParent<SoftWall>() != null;
    }
}
