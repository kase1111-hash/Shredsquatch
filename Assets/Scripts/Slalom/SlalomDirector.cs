using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Slalom
{
    /// <summary>
    /// The slalom courses near the rider: the flags and arches, the judge, the gate points and the
    /// finish bonuses (reported on SlalomEvents). Workstream H owns this file: until it lands there
    /// are no courses.
    /// </summary>
    public sealed class SlalomDirector : MonoBehaviour
    {
        /// <summary>The one director in the scene (created by SceneInitializer.EnsureSystems).</summary>
        public static SlalomDirector Instance { get; private set; }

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

        /// <summary>True while a course is being ridden. Stub: false.</summary>
        public bool OnCourse => false;

        /// <summary>1-based number of the next gate to ride (1-10), for "GATE 4/10"; 0 when not on a course. Stub: 0.</summary>
        public int ActiveGate => 0;

        /// <summary>The gates on the course being ridden (10), else 0. Stub: 0.</summary>
        public int ActiveGateCount => 0;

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
