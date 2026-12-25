using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// The banks of a snow tunnel, up to 40 degrees: ground to ride on, that turns the nose back down to the floor (SnowTunnelRide).
    /// A marker with nothing in it but the tunnel's way, put on the collider's own object. NPC riders take it for snow.
    /// </summary>
    public class SnowTunnelBank : MonoBehaviour
    {
        /// <summary>The course x of the tunnel's middle at the course z given: which way it leads there.</summary>
        public System.Func<double, double> Middle;

        /// <summary>The tunnel's way at a place in the world, flat, any length.</summary>
        public Vector3 WayAt(double courseZ)
        {
            return Middle == null ? Vector3.forward : new Vector3((float)(Middle(courseZ + 2) - Middle(courseZ - 2)), 0f, 4f);
        }
    }
}
