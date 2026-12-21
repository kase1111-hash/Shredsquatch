using UnityEngine;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// A park box the rider slides along on top of. Lives on the box root, which is pitched and
    /// yawed but never rolled; the deck runs along the root's local +Z between DeckStartZ and DeckEndZ.
    /// </summary>
    public class GrindSurface : MonoBehaviour
    {
        public RailType Type = RailType.FunBox;
        public float DeckStartZ = 0f;
        public float DeckEndZ = 1f;
        public float DeckHalfWidth = 0.8f;

        // Grind lines (GrindLineBuilder, workstream D): benches, ledges, scattered rails and lift
        // cables. Until D lands nothing builds one and the members below are stubs.

        /// <summary>A grind line (GrindLineBuilder): the deck is LocalPoints joined by DeckColliders, opened by GrindLineGate.</summary>
        public bool IsLine;

        /// <summary>High above the snow (a lift cable): a drop off it waits GrindLineRules.HighDropTime before the deck can reopen.</summary>
        public bool High;

        /// <summary>Most points one grind of this line pays before multipliers; 0 = GrindLineRules.Cap's default for the type (Bench 1000, Ledge 1500, Cable 4000).</summary>
        public int PointsCap;

        /// <summary>The line in this root's frame (x 0, z rising from 0 to DeckEndZ), riding order.</summary>
        public Vector3[] LocalPoints;

        /// <summary>The line's deck colliders, one per segment, off until GrindLineGate opens them.</summary>
        public BoxCollider[] DeckColliders;

        /// <summary>
        /// Lines of one group (one lift cable's two sides, a chain's segments): a re-snap within 0.25 s
        /// onto a line of the same group (after a hop over a chair) continues the grind. 0 = none.
        /// </summary>
        public int LineGroup;

        /// <summary>
        /// The line that carries on from this one's end (a lift cable built as a chain of straight
        /// segments): reaching the end of this line rides straight on onto Next with the same trick,
        /// score and timer, no exit. Null = the line ends.
        /// </summary>
        public GrindSurface Next;

        /// <summary>World height of the line above the world point's spot on the axis (held at the end heights beyond the ends). Stub: the root's height.</summary>
        public float LineHeightAt(Vector3 world)
        {
            return transform.position.y;
        }

        /// <summary>Horizontal length of the line (DeckEndZ - DeckStartZ).</summary>
        public float LineLength => DeckEndZ - DeckStartZ;

        /// <summary>Whether the deck colliders are on. Stub: false.</summary>
        public bool DeckOpen { get; private set; }

        /// <summary>Turns the deck colliders on or off; changes only on a change. Stub: does nothing.</summary>
        public void SetDeckOpen(bool open)
        {
        }

        public Vector3 AxisFlat
        {
            get
            {
                Vector3 f = transform.forward;
                f.y = 0f;
                return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
            }
        }

        public Vector3 RightFlat
        {
            get
            {
                Vector3 r = transform.right;
                r.y = 0f;
                return r.sqrMagnitude > 1e-6f ? r.normalized : Vector3.right;
            }
        }

        public float AxisYaw
        {
            get
            {
                Vector3 f = AxisFlat;
                return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            }
        }

        /// <summary>Signed horizontal distance of a world point from the box axis (+ = right).</summary>
        public float LateralOffset(Vector3 world)
        {
            return Vector3.Dot(world - transform.position, RightFlat);
        }

        public bool IsOnDeck(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return local.z >= DeckStartZ - 0.25f
                && local.z <= DeckEndZ + 0.25f
                && Mathf.Abs(local.x) <= DeckHalfWidth + 0.3f;
        }

        /// <summary>0 at the start of the deck, 1 at its end.</summary>
        public float GetProgress(Vector3 world)
        {
            float length = DeckEndZ - DeckStartZ;
            if (length <= 0f) return 1f;
            return Mathf.Clamp01((transform.InverseTransformPoint(world).z - DeckStartZ) / length);
        }
    }
}
