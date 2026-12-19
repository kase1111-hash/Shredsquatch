using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tracks
{
    /// <summary>
    /// The marks left in the snow: the rider's board, the other riders' skis and boards, the
    /// Sasquatch's prints and the animals' tracks, drawn on the snow and fading out after a while.
    /// One system for the whole slope (built in SceneInitializer.EnsureSystems); everything that
    /// leaves a mark calls it. Marks are cleared when a run starts and at the title.
    ///
    /// Two ways to leave a mark: a stroke (a continuous line: open one, Mark it every frame,
    /// close it when done) and a stamp (one print or patch).
    /// </summary>
    [DefaultExecutionOrder(900)]
    public class SnowTrackSystem : MonoBehaviour
    {
        public static SnowTrackSystem Instance { get; private set; }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        /// <summary>Marks alive on the slope now (laid and not yet faded away).</summary>
        public int SegmentCount => 0;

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

        /// <summary>The rider whose board leaves the main track.</summary>
        public void SetPlayer(GameObject player)
        {
        }

        /// <summary>The terrain the marks lie on.</summary>
        public void SetTerrain(TerrainGenerator terrain)
        {
        }

        /// <summary>A slot for a continuous mark (a slide, a line); -1 when none is free (then Mark and Lift do nothing).</summary>
        public int OpenStroke()
        {
            return -1;
        }

        /// <summary>Done with a stroke: what it laid stays and fades; the slot is free again.</summary>
        public void CloseStroke(int stroke)
        {
        }

        /// <summary>
        /// Where a stroke's owner is now: call every frame it moves. The system lays a new section
        /// when it has come far enough or turned. position is on the ground; heading is radians
        /// about +Y from +Z; width is metres across; strength 0..1 (how deep or dark); the mark
        /// fades away over lifeSeconds. contact false (in the air): nothing is laid and the line
        /// breaks.
        /// </summary>
        public void Mark(int stroke, Vector3 position, float headingRad, TrackKind kind, float width, float strength,
            float lifeSeconds, bool contact)
        {
        }

        /// <summary>Break a stroke here (a teleport, hiding, taking off): the next Mark starts a new line.</summary>
        public void Lift(int stroke)
        {
        }

        /// <summary>
        /// One print or patch, centred on position (on the ground), turned yaw radians about +Y
        /// from +Z: length along that, width across, strength 0..1, fading away over lifeSeconds.
        /// </summary>
        public void Stamp(Vector3 position, float yawRad, float length, float width, TrackKind kind, float strength,
            float lifeSeconds)
        {
        }

        /// <summary>The snow's surface as it is drawn at (x, z): exact height and its normal. False where no snow is loaded.</summary>
        public bool TryGetSurface(float x, float z, out float height, out Vector3 normal)
        {
            height = 0f;
            normal = Vector3.up;
            return false;
        }

        /// <summary>Every mark gone now (a run starts, back to the title).</summary>
        public void ClearAll()
        {
        }
    }
}
