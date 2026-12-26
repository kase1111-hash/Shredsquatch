using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Open snow for a rider who is held where they are (OutdoorRescue): only ever further down the
    /// mountain, row by row, and with a clear run on from it when there is one, so they are not put straight
    /// into the next thing. OpenSnow says what is open; this also keeps off anything built on the Ground
    /// layer (a terrace, a deck's side), which OpenSnow does not look at.
    /// </summary>
    public static class SnowAhead
    {
        private const float RunRadius = 0.5f, RunHeight = 1.3f, RunMetres = 6f;    // the ride on from a spot
        private const float BuiltReach = 1.1f;                                     // room round the body to built ground

        /// <summary>feet: where the rider's feet go. atLeast: metres down the mountain at the least. False when no spot will do.</summary>
        public static bool TryFind(SnowboardPhysics physics, Transform rider, Collider[] buffer, List<TreeLineTree> trees,
            float radius, float skin, float atLeast, out Vector3 feet)
        {
            Vector3 from = rider.position;
            feet = from;
            TerrainGenerator terrain = physics.Terrain;
            int groundMask = physics.GroundMask;
            bool any = false;
            for (int row = 0; row < OutdoorRescue.Rows; row++)
            {
                OutdoorRescue.Spot(row * OutdoorRescue.PerRow, out _, out float down);
                if (down < atLeast) continue;
                float z = from.z + down;
                bool known = Line(terrain, from.x, CourseOrigin.CourseZ(from.z), CourseOrigin.CourseZ(z), out float line, out bool only);

                // The first of a row is where that part of the course says riders belong
                for (int place = known && !only ? -1 : 0; place < OutdoorRescue.PerRow; place++)
                {
                    float x = line;
                    if (place >= 0)
                    {
                        OutdoorRescue.Spot(row * OutdoorRescue.PerRow + place, out float dx, out _);
                        x = (only ? line : from.x) + dx;
                    }

                    if (!OpenSnow.TrySnowAt(x, z, from.y, groundMask, out RaycastHit hit)) continue;
                    if (!OpenSnow.IsOpen(terrain, hit.point, rider, buffer, trees, true)) continue;
                    if (NearBuilt(hit.point, rider, buffer)) continue;

                    bool clear = RunsOn(hit, rider);
                    if (!clear && any) continue;
                    feet = hit.point + Vector3.up * (CrestPop.RestGap(radius, skin, hit.normal.y) + RiderRelocation.Lift);
                    if (clear) return true;
                    any = true;
                }
            }
            return any;
        }

        // The x riders belong at down there (a gully's floor, a line between the trunks, a sidewalk, a creek,
        // a gate through the thin ice, clear of what stands in the light show and the resort, off the ice river's walls, beside
        // a mine shaft, on a canyon's floor).
        // only: nowhere but round it will do, the gully having walls
        private static bool Line(TerrainGenerator terrain, float x, double fromZ, double z, out float line, out bool only)
        {
            line = x;
            only = false;
            if (terrain == null) return false;
            int seed = terrain.Seed;

            // Through one of the couloir's ridges down the tunnel, and on down the gully that it comes out in
            if (IndoorZone.Tunnel == UnderKind.SnowTunnel && SnowTunnelLayout.On(terrain.Features) && SnowTunnelThrough.TryAlong(seed, x, fromZ, z, out double through))
            {
                line = (float)through;
                only = true;
                return true;
            }
            double beside = SnowTunnelLayout.NearestOpenX(seed, terrain.Features, x, z, IndoorZone.Tunnel == UnderKind.SnowTunnel);
            if (beside != x)
            {
                line = (float)beside;
                return true;
            }
            switch (CourseMap.SectionAt(z))
            {
                case CourseSection.Couloir:
                    double floor = CourseMap.SectionAt(fromZ) == CourseSection.Couloir
                        ? CourseMap.AlongGully(seed, CourseMap.NearestFloorX(seed, x, fromZ, RiderRelocation.GullyMargin), fromZ, z)
                        : x;
                    line = (float)CourseMap.NearestFloorX(seed, floor, z, RiderRelocation.GullyMargin);
                    only = true;
                    return true;
                case CourseSection.TreeLine:
                    line = (float)CourseMap.NearestClearX(seed, x, z);
                    return true;
                case CourseSection.Town:
                    line = (float)TownLayout.NearestSafeX(seed, x, z);
                    return true;
                case CourseSection.Boulders:
                    if (terrain.Features == null || !terrain.Features.Sections) return false;
                    line = (float)BoulderFieldLayout.NearestCreekX(seed, x, z);
                    return true;
                case CourseSection.Lake:
                    if (!LakeLayout.On(terrain.Features)) return false;
                    line = (float)LakeLayout.NearestOpenX(seed, x, z);
                    return true;
                case CourseSection.LightShow:
                    if (!LightShowLayout.On(terrain.Features)) return false;
                    line = (float)LightShowLayout.NearestOpenX(seed, x, z);
                    return true;
                case CourseSection.Resort:
                    if (!ResortLayout.On(terrain.Features)) return false;
                    line = (float)ResortLayout.NearestOpenX(seed, x, z);
                    return true;
                case CourseSection.IceRiver:
                    if (!IceRiverLayout.On(terrain.Features)) return false;
                    line = (float)IceRiverLayout.NearestOpenX(seed, x, z);
                    return true;
                case CourseSection.Mountain:
                    only = CanyonLayout.OnFloor(seed, terrain.Features, x, fromZ, out _) && CanyonLayout.OnFloor(seed, terrain.Features, CanyonLayout.Along(seed, terrain.Features, x, fromZ, z), z, out _);
                    line = (float)BigRideLayout.NearestOpenX(seed, terrain.Features, CanyonLayout.Along(seed, terrain.Features, x, fromZ, z), z);
                    return only || line != x;
                default:
                    return false;
            }
        }

        // Something built on the Ground layer within reach of the body: the snow under it is no place to stand
        private static bool NearBuilt(Vector3 snow, Transform rider, Collider[] buffer)
        {
            int mask = 1 << ParkFeatureBuilder.GroundLayer;
            int count = Physics.OverlapSphereNonAlloc(snow + Vector3.up * RiderRelocation.ProbeHeight, BuiltReach, buffer, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null || c.transform.IsChildOf(rider) || c.GetComponent<TerrainChunk>() != null) continue;
                return true;
            }
            return false;
        }

        // Nothing upright in the first metres straight down the slope
        private static bool RunsOn(RaycastHit snow, Transform rider)
        {
            Vector3 way = Vector3.ProjectOnPlane(Vector3.forward, snow.normal);
            if (way.sqrMagnitude < 1e-4f) return true;
            if (!Physics.SphereCast(snow.point + Vector3.up * RunHeight, RunRadius, way.normalized, out RaycastHit hit, RunMetres,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
            return hit.normal.y > WallRules.FaceUp || hit.collider.transform.IsChildOf(rider);
        }
    }
}
