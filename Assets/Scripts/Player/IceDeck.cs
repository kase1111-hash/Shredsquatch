using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A built deck of ice (the boulder field's ramps): the board slides on it as it does on the glacier,
    /// because SnowboardPhysics.UpdateGrip looks for this on whatever is underfoot.
    /// A marker: it holds nothing. Put it on the collider's object or a parent.
    /// </summary>
    public class IceDeck : MonoBehaviour
    {
    }
}
