using UnityEngine;

namespace Shredsquatch.Tricks
{
    /// <summary>
    /// A park box or grind line the rider slides along on top of. Lives on the root, which is
    /// pitched and yawed but never rolled (a line's root is yawed only); the deck runs along the
    /// root's local +Z between DeckStartZ and DeckEndZ.
    /// </summary>
    public class GrindSurface : MonoBehaviour
    {
        public RailType Type = RailType.FunBox;
        public float DeckStartZ = 0f;
        public float DeckEndZ = 1f;
        public float DeckHalfWidth = 0.8f;

        // Grind lines (GrindLineBuilder): benches, ledges, scattered rails and lift cables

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
        /// The boxes that make a rail solid from the side (FenceSolids), null or empty when it has none.
        /// GrindLineGate takes them away while the rider is on the rail or just off it (SetSidesAway).
        /// </summary>
        public BoxCollider[] SideColliders;

        /// <summary>Half the width of the solid side boxes (m).</summary>
        public float SideHalfWidth;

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

        /// <summary>
        /// The piece of the other rail beside this one (a mine shaft's two): a fall toward it is caught by it
        /// (TwinRailRules). Both rails share one LineGroup. Null = none.
        /// </summary>
        public GrindSurface Twin;

        /// <summary>
        /// The whole length (m) of the line this one is a piece of (its LineGroup): over
        /// GrindLineRules.LongLine it rides as a long line. 0 = not known, a short one.
        /// </summary>
        public float GroupLength;

        /// <summary>What the HUD calls a grind that starts here; null = the type's own name.</summary>
        public string DisplayName;

        /// <summary>A piece of a long line (GrindLineRules.IsLong).</summary>
        public bool IsLongLine => IsLine && GrindLineRules.IsLong(LineGroup, GroupLength);

        // The line's points along its axis and their heights, for LineHeightAt (built on first use)
        private float[] _along;
        private float[] _height;
        private bool _started;

        /// <summary>World height of the line above the world point's spot on the axis (held at the end heights beyond the ends).</summary>
        public float LineHeightAt(Vector3 world)
        {
            if (LocalPoints == null || LocalPoints.Length == 0) return transform.position.y;
            if (_along == null || _along.Length != LocalPoints.Length)
            {
                _along = new float[LocalPoints.Length];
                _height = new float[LocalPoints.Length];
            }
            for (int i = 0; i < LocalPoints.Length; i++)
            {
                _along[i] = LocalPoints[i].z;
                _height[i] = LocalPoints[i].y;
            }
            float z = transform.InverseTransformPoint(world).z;
            return transform.position.y + GrindLineRules.HeightAt(_along, _height, z);
        }

        /// <summary>Horizontal length of the line (DeckEndZ - DeckStartZ).</summary>
        public float LineLength => DeckEndZ - DeckStartZ;

        /// <summary>Whether the deck colliders are on.</summary>
        public bool DeckOpen { get; private set; }

        /// <summary>Turns the deck colliders on or off; changes them only on a change.</summary>
        public void SetDeckOpen(bool open)
        {
            if (open == DeckOpen) return;
            DeckOpen = open;
            if (DeckColliders == null) return;
            for (int i = 0; i < DeckColliders.Length; i++)
            {
                if (DeckColliders[i] != null) DeckColliders[i].enabled = open;
            }
        }

        /// <summary>It has a solid side at all (SideColliders).</summary>
        public bool HasSides => SideColliders != null && SideColliders.Length > 0;

        /// <summary>The solid side is away: the rider rides the rail, or has not yet got clear of it.</summary>
        public bool SidesAway { get; private set; }

        /// <summary>Takes the solid side away, or puts it back; changes the colliders only on a change.</summary>
        public void SetSidesAway(bool away)
        {
            if (away == SidesAway) return;
            SidesAway = away;
            if (SideColliders == null) return;
            for (int i = 0; i < SideColliders.Length; i++)
            {
                if (SideColliders[i] != null) SideColliders[i].enabled = !away;
            }
        }

        /// <summary>
        /// Whether a grind on this line carries straight on onto other: other is this line's Next,
        /// or both are lines of the same LineGroup.
        /// </summary>
        public bool CarriesOnTo(GrindSurface other)
        {
            if (other == null || other == this) return false;
            if (Next == other) return true;
            return IsLine && other.IsLine && LineGroup != 0 && other.LineGroup == LineGroup;
        }

        private void Start()
        {
            _started = true;
            if (IsLine) GrindLineIndex.Register(this);
        }

        private void OnEnable()
        {
            if (IsLine && _started) GrindLineIndex.Register(this);
        }

        private void OnDisable()
        {
            GrindLineIndex.Unregister(this);
            SetDeckOpen(false);
            SetSidesAway(false);
        }

        private void OnDestroy()
        {
            GrindLineIndex.Unregister(this);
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
