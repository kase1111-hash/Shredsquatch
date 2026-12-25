using UnityEngine;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// A floor for a fallen or held-up rider to stand on inside a building, where OpenSnow's search
    /// from high over the mountain would find the roof: the snow floor or a deck that pulls like snow
    /// (SignedDeck), inside a zone when the rider is in one, upright enough, with nothing solid within RiderRelocation.Reach
    /// and never on the far side of a wall. The floor is looked for from just over the rider's own
    /// height and under the ceiling.
    ///
    /// tunnel: the rider is in a tunnel (IndoorZone.InTunnel), or falls into one. Then only a floor under that roof
    /// counts, looked for down along its fall (IndoorZone.Follow) and clear of its soft walls, and the mountain's own
    /// snow is one. Without it a passage is no building, and its floor is never offered: from the top of a deck with a
    /// tunnel below, that floor is the bottom of a hole.
    /// </summary>
    public static class IndoorFloor
    {
        private const float ProbeAbove = 2f;        // from this far over the height it is expected at...
        private const float ProbeDown = 12f;        // ...down this far
        private const float MostUp = 1f;            // a spot this much higher than the rider is some other floor
        private const float BodyLow = 0.8f, BodyHigh = 1.3f, BodyRoom = 0.65f;  // a body that fits beside a soft wall: a capsule from here to here over the floor

        // A body's slide (SlideEnd): a step, how far over the last one the ground is looked for, how far under it is a hole, and how deep one is
        private const float WayStep = 1f, WayUp = 1.5f, WayDown = 3f, HoleDepth = 40f;
        private const float ShortOfHole = 1.5f, MostSlide = 100f;

        private static readonly RaycastHit[] s_hits = new RaycastHit[16];

        /// <summary>The floor at (x, z), looked for from near height nearY, under any ceiling there.</summary>
        public static bool TryAt(float x, float z, float nearY, int groundMask, out RaycastHit hit, bool tunnel = false)
        {
            float top = nearY + ProbeAbove;
            var body = new Vector3(x, nearY + IndoorWatcher.BodyMiddle, z);
            IndoorZone zone = tunnel ? IndoorZone.Over(body) : IndoorZone.At(body);
            if (zone != null) top = Mathf.Min(top, zone.RoofAt(body) - IndoorView.ProbeUnderRoof);

            if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out hit, ProbeDown, groundMask, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.normal.y < RiderRelocation.MinSnowUp || hit.point.y > nearY + MostUp) return false;
            bool deck = hit.collider.GetComponentInParent<SignedDeck>() != null;
            if (!deck && hit.collider.GetComponent<TerrainChunk>() == null) return false;
            if (tunnel) return IndoorZone.Over(hit.point + Vector3.up * IndoorWatcher.BodyMiddle) != null;

            // A rider in no zone may be on a roof or a deck of the park: any other bit of deck will do
            return (deck && IndoorZone.Current == null) || IndoorZone.At(hit.point + Vector3.up * IndoorWatcher.BodyMiddle) != null;
        }

        /// <summary>True when nothing solid is within RiderRelocation.Reach of the point a metre over the floor.</summary>
        public static bool IsClear(Vector3 floor, Transform rider, Collider[] buffer)
        {
            Vector3 centre = floor + Vector3.up * RiderRelocation.ProbeHeight;
            int count = Physics.OverlapSphereNonAlloc(centre, RiderRelocation.Reach, buffer, OpenSnow.SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null || (rider != null && c.transform.IsChildOf(rider))) continue;
                if (c.GetComponent<TerrainChunk>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>True when a body standing on a spot is in no soft wall: those are Ground, which IsClear does not look at.</summary>
        private static bool FitsBesideSoftWalls(Vector3 floor, int groundMask, Collider[] buffer)
        {
            int count = Physics.OverlapCapsuleNonAlloc(floor + Vector3.up * BodyLow, floor + Vector3.up * BodyHigh, BodyRoom, buffer, groundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (SoftWall.Is(buffer[i])) return false;
            return true;
        }

        /// <summary>
        /// Where a body that slides from from toward to (at the feet) ends, step by step over whatever is under it: to, at the
        /// height of the ground, the deck or the tunnel's floor there; or a little short of the first hole on the way that
        /// drops through the roof of a tunnel (the river's ice). cut: it is short. Any other edge is slid over: there
        /// is snow under a roof's.
        /// </summary>
        public static Vector3 SlideEnd(Vector3 from, Vector3 to, int groundMask, out bool cut)
        {
            cut = false;
            var way = new Vector3(to.x - from.x, 0f, to.z - from.z);
            float length = way.magnitude;
            if (!(length > 0.01f) || length > MostSlide) return to;
            way /= length;

            Vector3 last = from;
            for (float at = Mathf.Min(WayStep, length); ; at = Mathf.Min(at + WayStep, length))
            {
                Vector3 place = from + way * at;
                place.y = last.y + WayUp;
                if (Physics.Raycast(place, Vector3.down, out RaycastHit hit, WayUp + HoleDepth, groundMask, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance > WayUp + WayDown && IndoorZone.InTunnel(hit.point) && !IndoorZone.InTunnel(last))
                    {
                        cut = true;
                        Vector3 end = from + way * Mathf.Max(0f, at - WayStep - ShortOfHole);
                        end.y = last.y;
                        return end;
                    }
                    last = hit.point;
                }
                else last = new Vector3(place.x, last.y, place.z);
                if (at >= length) return last;
            }
        }

        /// <summary>True when a wall (LodgeWall, SoftWall) stands between the rider and a spot, a metre over the floor.</summary>
        public static bool WallBetween(Vector3 from, Vector3 to)
        {
            Vector3 start = from + Vector3.up * RiderRelocation.ProbeHeight;
            Vector3 way = to + Vector3.up * RiderRelocation.ProbeHeight - start;
            float length = way.magnitude;
            if (length < 0.01f) return false;

            int count = Physics.RaycastNonAlloc(start, way / length, s_hits, length, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = s_hits[i].collider;
                if (c != null && (c.GetComponentInParent<LodgeWall>() != null || SoftWall.Is(c))) return true;
            }
            return false;
        }

        /// <summary>
        /// The nearest floor to from (RiderRelocation.Spot order: itself, then downhill or beside it) the
        /// rider could get to without going through a wall. within: metres from from at most. aheadOnly:
        /// only spots further down the mountain than from, for a rider who is held up where they are.
        /// </summary>
        public static bool TryFind(SnowboardPhysics physics, Vector3 from, Transform rider, Collider[] buffer,
            float radius, float skin, float within, bool aheadOnly, out Vector3 feet, bool tunnel = false)
        {
            feet = from;
            for (int i = 0; i < RiderRelocation.Count; i++)
            {
                RiderRelocation.Spot(i, out float dx, out float dz);
                if ((aheadOnly && dz <= 0f) || dx * dx + dz * dz > within * within + 0.01f) continue;
                float near = tunnel ? IndoorZone.Follow(from, from.x + dx, from.z + dz) : from.y;
                if (!TryAt(from.x + dx, from.z + dz, near, physics.GroundMask, out RaycastHit hit, tunnel)) continue;
                if (WallBetween(rider.position, hit.point) || !IsClear(hit.point, rider, buffer)) continue;
                if (tunnel && !FitsBesideSoftWalls(hit.point, physics.GroundMask, buffer)) continue;
                feet = Feet(hit, radius, skin);
                return true;
            }
            return false;
        }

        /// <summary>
        /// The last resort: the nearest floor ahead, whatever stands between (IndoorRescue.Spot), looked
        /// for down the building row by row at the height the floor was last found at. The rooms nobody
        /// can ride are solid, so a spot with room round it is on a way through.
        /// </summary>
        public static bool TryFindAhead(SnowboardPhysics physics, Transform rider, Collider[] buffer,
            float radius, float skin, float atLeast, out Vector3 feet, bool tunnel = false)
        {
            Vector3 from = rider.position;
            feet = from;
            Vector3 last = from;        // the last row's floor
            for (int row = 0; row < IndoorRescue.Rows; row++)
            {
                Vector3 found = last;
                bool any = false;
                for (int i = 0; i < IndoorRescue.PerRow; i++)
                {
                    IndoorRescue.Spot(row * IndoorRescue.PerRow + i, out float dx, out float dz);
                    float x = from.x + dx, z = from.z + dz;
                    float near = tunnel ? IndoorZone.Follow(last, x, z) : last.y;
                    if (!TryAt(x, z, near, physics.GroundMask, out RaycastHit hit, tunnel)) continue;
                    if (!any)
                    {
                        any = true;
                        found = hit.point;
                    }
                    if (dz < atLeast || !IsClear(hit.point, rider, buffer)) continue;
                    if (tunnel && !FitsBesideSoftWalls(hit.point, physics.GroundMask, buffer)) continue;
                    feet = Feet(hit, radius, skin);
                    return true;
                }
                last = found;
            }
            return false;
        }

        /// <summary>Where the rider's feet go over a floor.</summary>
        public static Vector3 Feet(RaycastHit floor, float radius, float skin)
            => floor.point + Vector3.up * (CrestPop.RestGap(radius, skin, floor.normal.y) + RiderRelocation.Lift);
    }
}
