using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Watches for the rider dropping into a crevasse. Then the fall, the dark and the squash,
    /// and the run ends (RunEndReason.Crevasse).
    /// </summary>
    public class CrevasseWatcher : MonoBehaviour
    {
        /// <summary>True from the moment the rider drops in until the run ends.</summary>
        public bool IsFalling { get; private set; }

        public void SetTerrain(TerrainGenerator terrain)
        {
        }
    }
}
