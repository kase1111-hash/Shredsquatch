using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A box inside a building: the camera, the chase, the crashes and the weather ask Current what
    /// the rider is in. Zones register themselves while they are enabled; there are no trigger
    /// events, so an unloaded chunk or a relocated rider can never leave a stale one behind. The box
    /// is in the object's own space, so it turns and moves with it.
    ///
    /// A tunnel is a row of them, end to end (32 m or less each, overlapping a little): Passage, HighRoof, Under what
    /// it is, CeilingGrade the fall of its roof there. Hundreds may be loaded: a look-up only opens the boxes whose
    /// outline on the ground it falls in.
    /// </summary>
    public class IndoorZone : MonoBehaviour
    {
        /// <summary>What is overhead in this box.</summary>
        public IndoorKind Kind = IndoorKind.OpenAir;

        /// <summary>The box, in the object's own space (m).</summary>
        public Vector3 Center;
        public Vector3 Size = Vector3.one;

        /// <summary>The underside of the roof at the box's middle, in the object's own space (m). Means nothing in the open air.</summary>
        public float CeilingY;

        /// <summary>
        /// Metres the roof falls for every metre along the object's own z. The box leans with it, floor and roof alike
        /// (RoofLine): Size.y is its height at any one place.
        /// </summary>
        public float CeilingGrade;

        /// <summary>
        /// Only a way through under a building, open at both ends: the camera keeps under it and it does not snow in it (Overhead,
        /// Over), but nobody in it is indoors: the chase, the storm and the avalanche go on as outside (Current, At).
        /// </summary>
        public bool Passage;

        /// <summary>The kind of tunnel this is a piece of; None for the way under a house.</summary>
        public UnderKind Under;

        /// <summary>How much of the tunnel's shade there is in this piece, 0-1: less at a mouth and under a hole in the roof.</summary>
        public float Shade = 1f;

        // The zones, and where each one's box lies on the ground (world), measured when it is first looked for
        private struct Outline
        {
            public float X0, X1, Z0, Z1;
            public bool Measured;
        }

        private const float Slack = 0.05f;              // m round an outline, for rounding
        private const int MeasuredAFrame = 8;           // boxes measured afresh every frame, in turn: one that was moved or changed is found again

        private static readonly List<IndoorZone> s_zones = new List<IndoorZone>();
        private static Outline[] s_outlines = new Outline[64];
        private static bool s_unmeasured;
        private static int s_turn;
        private static bool s_listening;

        /// <summary>The zone the rider was in when Refresh last looked, or null.</summary>
        public static IndoorZone Current { get; private set; }

        /// <summary>The same with the passages: what is over the rider's head, or null.</summary>
        public static IndoorZone Overhead { get; private set; }

        /// <summary>The kind of tunnel the rider is in, None outside one.</summary>
        public static UnderKind Tunnel => Overhead != null ? Overhead.Under : UnderKind.None;

        /// <summary>
        /// True while the rider is where no rock can come: in a tube of snow or a mine. Not under the river's ice, whose bed is
        /// wide and open to its holes.
        /// </summary>
        public static bool Sheltered => Tunnel == UnderKind.SnowTunnel || Tunnel == UnderKind.Mine;

        /// <summary>The underside of the roof in world space, at the box's middle.</summary>
        public float WorldCeilingY => transform.TransformPoint(new Vector3(Center.x, CeilingY, Center.z)).y;

        /// <summary>The underside of the roof in world space at the box's middle, or +infinity in the open air.</summary>
        public float RoofOver => Kind == IndoorKind.OpenAir ? float.PositiveInfinity : WorldCeilingY;

        /// <summary>
        /// The underside of the roof (world height) over a place in the world, or +infinity in the open air. It is carried on
        /// along its fall past the ends of the box, so the next piece of a tunnel takes over without a step.
        /// </summary>
        public float RoofAt(Vector3 world)
        {
            if (Kind == IndoorKind.OpenAir) return float.PositiveInfinity;
            Vector3 local = transform.InverseTransformPoint(world);
            local.y = RoofLine.At(CeilingY, CeilingGrade, Center.z, local.z);
            return transform.TransformPoint(local).y;
        }

        /// <summary>The world z of the box's furthest point down the mountain.</summary>
        public float WorldEndZ
        {
            get
            {
                Transform t = transform;
                Vector3 half = Size * 0.5f;
                return t.TransformPoint(Center).z
                    + Mathf.Abs(t.TransformVector(new Vector3(half.x, 0f, 0f)).z)
                    + Mathf.Abs(t.TransformVector(new Vector3(0f, half.y, 0f)).z)
                    + Mathf.Abs(t.TransformVector(new Vector3(0f, -CeilingGrade * half.z, half.z)).z);
            }
        }

        private void OnEnable()
        {
            if (!s_listening)
            {
                s_listening = true;
                CourseOrigin.Shifted += HandleShifted;
            }
            if (s_zones.Contains(this)) return;
            if (s_zones.Count == s_outlines.Length) System.Array.Resize(ref s_outlines, s_outlines.Length * 2);
            s_outlines[s_zones.Count] = default;    // its box is not filled in yet: measured at the next look
            s_zones.Add(this);
            s_unmeasured = true;
        }

        private void OnDisable()
        {
            int i = s_zones.IndexOf(this);
            if (i >= 0)
            {
                s_zones.RemoveAt(i);
                System.Array.Copy(s_outlines, i + 1, s_outlines, i, s_zones.Count - i);
            }
            if (Current == this) Current = null;
            if (Overhead == this) Overhead = null;
        }

        /// <summary>True when a world position is inside the box.</summary>
        public bool Contains(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world) - Center;
            return RoofLine.Holds(local.x, local.y, local.z, Size.x * 0.5f, Size.y * 0.5f, Size.z * 0.5f, CeilingGrade);
        }

        /// <summary>Metres across the ground from a place to the box along a way: 0 inside, +infinity when it is passed by.</summary>
        public float Ahead(Vector3 from, Vector3 way)
        {
            Vector3 local = transform.InverseTransformPoint(from) - Center, along = transform.InverseTransformVector(way);
            return RoofLine.Ahead(local.x, local.z, along.x, along.z, Size.x * 0.5f, Size.z * 0.5f);
        }

        /// <summary>The strictest zone round a world position, or null. A passage is none.</summary>
        public static IndoorZone At(Vector3 world) => Find(world, false);

        /// <summary>The same with the passages.</summary>
        public static IndoorZone Over(Vector3 world) => Find(world, true);

        private static IndoorZone Find(Vector3 world, bool passages)
        {
            if (s_unmeasured) MeasureNew();
            float x = world.x, z = world.z;
            IndoorZone best = null;
            for (int i = 0; i < s_zones.Count; i++)
            {
                ref Outline o = ref s_outlines[i];
                if (x < o.X0 || x > o.X1 || z < o.Z0 || z > o.Z1) continue;
                IndoorZone zone = s_zones[i];
                if (zone.Passage && !passages || best != null && zone.Kind <= best.Kind) continue;
                if (zone.Contains(world)) best = zone;
            }
            return best;
        }

        /// <summary>True for feet on the floor of a tunnel (Under), not on what is over it.</summary>
        public static bool InTunnel(Vector3 feet)
        {
            IndoorZone zone = Over(feet + Vector3.up * IndoorWatcher.BodyMiddle);
            return zone != null && zone.Under != UnderKind.None;
        }

        /// <summary>
        /// True within margin metres (across the ground, whatever the height) of a tunnel with something heaped over it: of snow, or a mine. Not
        /// the ice river's, whose ice is RideLevels' to know.
        /// </summary>
        public static bool NearTunnel(Vector3 world, float margin)
        {
            if (s_unmeasured) MeasureNew();
            for (int i = 0; i < s_zones.Count; i++)
            {
                ref Outline o = ref s_outlines[i];
                if (world.x < o.X0 - margin || world.x > o.X1 + margin || world.z < o.Z0 - margin || world.z > o.Z1 + margin) continue;
                if (s_zones[i].Under == UnderKind.SnowTunnel || s_zones[i].Under == UnderKind.Mine) return true;
            }
            return false;
        }

        /// <summary>
        /// The x of the middle of the snow tunnel at world z whose piece lies nearest to x, within reach metres of it: the line down a tunnel that bends.
        /// False where there is none.
        /// </summary>
        public static bool TryTunnelLine(float x, float z, float reach, out float middleX)
        {
            if (s_unmeasured) MeasureNew();
            middleX = x;
            float nearest = reach;
            for (int i = 0; i < s_zones.Count; i++)
            {
                ref Outline o = ref s_outlines[i];
                if (z < o.Z0 || z > o.Z1 || x < o.X0 - reach || x > o.X1 + reach) continue;
                IndoorZone zone = s_zones[i];
                if (zone.Under != UnderKind.SnowTunnel) continue;

                // Along the piece's own way from its middle, to where that crosses z
                Vector3 at = zone.transform.TransformPoint(zone.Center), way = zone.transform.forward;
                float line = Mathf.Abs(way.z) > 0.2f ? at.x + way.x / way.z * (z - at.z) : at.x;
                float off = Mathf.Abs(line - x);
                if (off >= nearest) continue;
                nearest = off;
                middleX = line;
            }
            return nearest < reach;
        }

        /// <summary>
        /// The height the ground is looked for at (x, z) by someone at from (world, at the feet): the same height as from, but
        /// down a tunnel as far under its roof as they are, however steeply it falls.
        /// </summary>
        public static float Follow(Vector3 from, float x, float z)
        {
            Vector3 up = Vector3.up * IndoorWatcher.BodyMiddle;
            IndoorZone here = Over(from + up);
            if (here == null || here.Under == UnderKind.None || here.Kind == IndoorKind.OpenAir) return from.y;

            float room = here.RoofAt(from) - from.y;
            var at = new Vector3(x, from.y, z);
            at.y = here.RoofAt(at) - room;
            IndoorZone there = Over(at + up);
            return there == null || there.Under == UnderKind.None || there.Kind == IndoorKind.OpenAir ? at.y : there.RoofAt(at) - room;
        }

        private static void MeasureNew()
        {
            s_unmeasured = false;
            for (int i = 0; i < s_zones.Count; i++) if (!s_outlines[i].Measured) Measure(i);
        }

        private static void Measure(int i)
        {
            IndoorZone zone = s_zones[i];
            Transform t = zone.transform;
            Vector3 half = zone.Size * 0.5f, at = t.TransformPoint(zone.Center);
            Vector3 a = t.TransformVector(new Vector3(half.x, 0f, 0f)), b = t.TransformVector(new Vector3(0f, half.y, 0f));
            Vector3 c = t.TransformVector(new Vector3(0f, -zone.CeilingGrade * half.z, half.z));
            float x = Mathf.Abs(a.x) + Mathf.Abs(b.x) + Mathf.Abs(c.x) + Slack, z = Mathf.Abs(a.z) + Mathf.Abs(b.z) + Mathf.Abs(c.z) + Slack;
            s_outlines[i] = new Outline { X0 = at.x - x, X1 = at.x + x, Z0 = at.z - z, Z1 = at.z + z, Measured = true };
        }

        // The world moved, and the zones with it (whoever hears of it first)
        private static void HandleShifted(Vector3 delta)
        {
            for (int i = 0; i < s_zones.Count; i++)
            {
                ref Outline o = ref s_outlines[i];
                o.X0 += delta.x;
                o.X1 += delta.x;
                o.Z0 += delta.z;
                o.Z1 += delta.z;
            }
        }

        /// <summary>Look again for the zone the rider is in. Once a frame, before the camera and the chase.</summary>
        public static void Refresh(Vector3 rider)
        {
            for (int n = Mathf.Min(MeasuredAFrame, s_zones.Count); n > 0; n--)
            {
                s_turn = s_turn + 1 < s_zones.Count ? s_turn + 1 : 0;
                Measure(s_turn);
            }
            Current = At(rider);
            Overhead = Over(rider);
        }

        /// <summary>No rider to look for (it was switched off): in no zone.</summary>
        public static void Forget()
        {
            Current = Overhead = null;
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_zones.Clear();
            s_unmeasured = false;
            s_turn = 0;
            CourseOrigin.Shifted -= HandleShifted;
            s_listening = false;
            Current = Overhead = null;
        }
    }
}
