using UnityEngine;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A fence (or the side of a rail) the rider bounces off: BounceFenceRules says how, CrashHandler does
    /// it. A marker on the solid's object or a parent; each collider under it is a box that runs along its
    /// own forward. Made by FenceSolids, which every fence in the game should go through.
    /// </summary>
    public sealed class BounceFence : MonoBehaviour
    {
        /// <summary>What a knock on it sounds like.</summary>
        public FenceMaterial Material = FenceMaterial.Wood;
    }
}
