using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Lifts
{
    /// <summary>
    /// The lift lines near the rider: towers, cables, stations, kickers, grind lines and the moving
    /// chairs and cabins. Hops and knock-offs are reported on LiftEvents. Workstream H owns this
    /// file: until it lands nothing is built.
    /// </summary>
    public sealed class LiftDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static LiftDirector Instance { get; private set; }

        private GameObject _player;
        private TerrainGenerator _terrain;

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>The lines with something built. Stub: 0.</summary>
        public int LiveLines => 0;

        /// <summary>Wired by SceneInitializer.WirePlayerInstance.</summary>
        public void SetPlayer(GameObject player)
        {
            _player = player;
        }

        /// <summary>Wired by SceneInitializer.WirePlayerInstance (reads Seed, Features and the ground each run).</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
            _terrain = terrain;
        }
    }
}
