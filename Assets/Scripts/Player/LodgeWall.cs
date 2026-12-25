using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A solid the rider brushes past in the park and the Alpine Lodge (walls, posts, planters, ledges,
    /// fences). It is judged by the speed into it, not by the speed along it: a glancing touch slides
    /// the rider on, only a hard square hit is a wipeout.
    /// Put it on the collider's object or a parent.
    /// </summary>
    public class LodgeWall : MonoBehaviour
    {
        /// <summary>
        /// km/h straight into it that is a wipeout, where less than the ride's own limit will do it (a mine's walls). 0: the
        /// ride's own (RideProfile.WallCrashKmh).
        /// </summary>
        public float CrashKmh;
    }
}
