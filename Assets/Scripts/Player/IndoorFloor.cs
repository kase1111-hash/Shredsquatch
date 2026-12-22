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
    /// </summary>
    public static class IndoorFloor
    {
        private const float ProbeAbove = 2f;        // from this far over the height it is expected at...
        private const float ProbeDown = 12f;        // ...down this far
        private const float MostUp = 1f;            // a spot this much higher than the rider is some other floor

        private static readonly RaycastHit[] s_hits = new RaycastHit[16];

        /// <summary>The floor at (x, z), looked for from near height nearY, under any ceiling there.</summary>
        public static bool TryAt(float x, float z, float nearY, int groundMask, out RaycastHit hit)
        {
            float top = nearY + ProbeAbove;
            IndoorZone zone = IndoorZone.At(new Vector3(x, nearY + IndoorWatcher.BodyMiddle, z));
            if (zone != null) top = Mathf.Min(top, zone.RoofOver - IndoorView.ProbeUnderRoof);

            if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out hit, ProbeDown, groundMask, QueryTriggerInteraction.Ignore))
                return false;
            if (hit.normal.y < RiderRelocation.MinSnowUp || hit.point.y > nearY + MostUp) return false;
            bool deck = hit.collider.GetComponentInParent<SignedDeck>() != null;
            if (!deck && hit.collider.GetComponent<TerrainChunk>() == null) return false;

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

        /// <summary>True when a LodgeWall stands between the rider and a spot, a metre over the floor.</summary>
        public static bool WallBetween(Vector3 from, Vector3 to)
        {
            Vector3 start = from + Vector3.up * RiderRelocation.ProbeHeight;
            Vector3 way = to + Vector3.up * RiderRelocation.ProbeHeight - start;
            float length = way.magnitude;
            if (length < 0.01f) return false;

            int count = Physics.RaycastNonAlloc(start, way / length, s_hits, length, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (s_hits[i].collider != null && s_hits[i].collider.GetComponentInParent<LodgeWall>() != null) return true;
            }
            return false;
        }

        /// <summary>
        /// The nearest floor to from (RiderRelocation.Spot order: itself, then downhill or beside it) the
        /// rider could get to without going through a wall. within: metres from from at most. aheadOnly:
        /// only spots further down the mountain than from, for a rider who is held up where they are.
        /// </summary>
        public static bool TryFind(SnowboardPhysics physics, Vector3 from, Transform rider, Collider[] buffer,
            float radius, float skin, float within, bool aheadOnly, out Vector3 feet)
        {
            feet = from;
            for (int i = 0; i < RiderRelocation.Count; i++)
            {
                RiderRelocation.Spot(i, out float dx, out float dz);
                if ((aheadOnly && dz <= 0f) || dx * dx + dz * dz > within * within + 0.01f) continue;
                if (!TryAt(from.x + dx, from.z + dz, from.y, physics.GroundMask, out RaycastHit hit)) continue;
                if (WallBetween(rider.position, hit.point) || !IsClear(hit.point, rider, buffer)) continue;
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
            float radius, float skin, float atLeast, out Vector3 feet)
        {
            Vector3 from = rider.position;
            feet = from;
            float level = from.y;
            for (int row = 0; row < IndoorRescue.Rows; row++)
            {
                float found = level;
                bool any = false;
                for (int i = 0; i < IndoorRescue.PerRow; i++)
                {
                    IndoorRescue.Spot(row * IndoorRescue.PerRow + i, out float dx, out float dz);
                    if (!TryAt(from.x + dx, from.z + dz, level, physics.GroundMask, out RaycastHit hit)) continue;
                    if (!any)
                    {
                        any = true;
                        found = hit.point.y;
                    }
                    if (dz < atLeast || !IsClear(hit.point, rider, buffer)) continue;
                    feet = Feet(hit, radius, skin);
                    return true;
                }
                level = found;
            }
            return false;
        }

        /// <summary>Where the rider's feet go over a floor.</summary>
        public static Vector3 Feet(RaycastHit floor, float radius, float skin)
            => floor.point + Vector3.up * (CrestPop.RestGap(radius, skin, floor.normal.y) + RiderRelocation.Lift);
    }
}
