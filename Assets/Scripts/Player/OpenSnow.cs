using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Player
{
    /// <summary>
    /// Open snow for a rider to stand on (decision 6): the mountain's own snow (a terrain chunk under
    /// the ground mask) no steeper than about 35 degrees, not in a building or by a crevasse, no
    /// solid within RiderRelocation.Reach of the point a metre over it, on a gully's floor in the
    /// couloir, clear of the trunks in the tree line and by the ice river and, in town, on open ground (a sidewalk, a back
    /// lane, an empty parking slot: never a traffic lane, TownLayout.IsOpenGround).
    /// </summary>
    public static class OpenSnow
    {
        /// <summary>What a crash comes from: Default (0, the factory's trees and rocks, props) and Obstacles (10: prefabs, cliffs, cabins, lodges).</summary>
        public const int SolidMask = (1 << 0) | (1 << 10);

        /// <summary>The snow at (x, z) under the rider's height: false off the terrain's snow or where too steep.</summary>
        public static bool TrySnowAt(float x, float z, float fromY, int groundMask, out RaycastHit hit)
        {
            var origin = new Vector3(x, fromY + RiderRelocation.ProbeAbove, z);
            if (!Physics.Raycast(origin, Vector3.down, out hit, RiderRelocation.ProbeLength, groundMask, QueryTriggerInteraction.Ignore))
                return false;
            return hit.collider.GetComponent<TerrainChunk>() != null && hit.normal.y >= RiderRelocation.MinSnowUp;
        }

        /// <summary>
        /// True when snow is a place to stand: see the class summary. onFloorOnly: in the couloir only
        /// a floor at least RiderRelocation.GullyMargin inside its edges counts (where riders are put);
        /// otherwise any floor (where a rider already is).
        /// </summary>
        public static bool IsOpen(TerrainGenerator terrain, Vector3 snow, Transform rider, Collider[] buffer,
            List<TreeLineTree> trees, bool onFloorOnly)
        {
            if (terrain != null)
            {
                int seed = terrain.Seed;
                double z = CourseOrigin.CourseZ(snow.z);
                if (StructureLayout.Blocks(seed, terrain.Features, snow.x, z)) return false;
                if (SectionLayouts.BlocksRider(seed, terrain.Features, snow.x, z)) return false;
                if (CragLayout.BlocksWithGap(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 1)) return false;
                if (BigRideLayout.BlocksStone(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 1)) return false;
                // In a canyon only its floor: behind the rock the snow is just as low, and nobody comes out from there
                if (System.Math.Abs(CanyonLayout.NearestFloorX(seed, terrain.Features, snow.x, z, onFloorOnly ? RiderRelocation.Reach + 0.5 : 0) - snow.x) > 0.01) return false;
                if (AFrameLayout.Blocks(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 1)) return false;
                if (SnowBeltLayout.Blocks(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 0.5)) return false;
                if (SummitLayout.Blocks(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 0.5)) return false;
                if (JumpGapLips.BlocksLanding(seed, terrain.Features, snow.x, z, RiderRelocation.Reach + 0.5)) return false;

                // In town: never in a traffic lane, a shop or a parked car's slot (sidewalks and back lanes are fine)
                if (!TownLayout.IsOpenGround(seed, snow.x, z)) return false;
                // Nor on a road across the slope, there or in a resort: the spots a few metres further down are clear of it
                if (StreetPlans.OnCrossRoad(terrain.Features, z, 1)) return false;

                // As PowerupSpawner.MayNearCrevasse: no crevasse comes near anything above the glacier
                if (z >= GlacierLayout.StartZ + GlacierLayout.SchrundInset - GlacierLayout.KeepOut
                    && GlacierLayout.NearCrevasse(seed, terrain.Features, snow.x, z, GlacierLayout.KeepOut)) return false;

                switch (CourseMap.SectionAt(z))
                {
                    case CourseSection.Couloir:
                        // In a snow tunnel its own floor, all the way through the ridge
                        if (IndoorZone.Tunnel == UnderKind.SnowTunnel && SnowTunnelLayout.On(terrain.Features) && SnowTunnelThrough.OnFloor(seed, snow.x, z)) break;
                        if (!CourseMap.TryGetGully(seed, snow.x, z, out CouloirGully g) || !g.OnFloor) return false;
                        if (onFloorOnly && (snow.x < g.FloorLeftX + RiderRelocation.GullyMargin
                            || snow.x > g.FloorRightX - RiderRelocation.GullyMargin)) return false;
                        break;
                    case CourseSection.TreeLine:
                        if (CourseMap.NearestTree(seed, snow.x, z, RiderRelocation.TreeClear, trees) < RiderRelocation.TreeClear) return false;
                        break;
                    case CourseSection.IceRiver:
                        if (IceRiverWood.NearTrunk(seed, terrain.Features, snow.x, z, RiderRelocation.TreeClear)) return false;
                        break;
                }
            }

            // On the ice river nobody is put down on the other side of the ice: in the bottom of a hole, or up on the banks from under it
            if (onFloorOnly && RideLevels.IceBetween(terrain, snow.x, snow.y, snow.z)) return false;

            // Snow with a tunnel's roof over it is seen from above only through a hole: nobody out in the open is put down there
            if (onFloorOnly && IndoorZone.Tunnel == UnderKind.None && IndoorZone.InTunnel(snow)) return false;

            Vector3 centre = snow + Vector3.up * RiderRelocation.ProbeHeight;
            int count = Physics.OverlapSphereNonAlloc(centre, RiderRelocation.Reach, buffer, SolidMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = buffer[i];
                if (c == null) continue;
                if (rider != null && c.transform.IsChildOf(rider)) continue;     // the rider's own colliders
                if (c.GetComponent<TerrainChunk>() != null) continue;            // the snow itself
                return false;
            }
            return true;
        }

        /// <summary>
        /// The nearest open snow to from, downhill or beside it (RiderRelocation.Spot order): in the
        /// couloir round the nearest floor x (CourseMap.NearestFloorX, margin 3), in the tree line round
        /// the nearest clear line (CourseMap.NearestClearX), in town round the nearest safe x
        /// (TownLayout.NearestSafeX: a sidewalk), in the boulder field round the nearest creek that runs right
        /// through (BoulderFieldLayout.NearestCreekX), on the frozen lake round the nearest
        /// place clear of thin ice and its run-up (LakeLayout.NearestOpenX: a gate), in the light show, the resort and the ice river round the
        /// nearest place clear of what is built there (NearestOpenX of their layouts), and on the open mountain beside a mine shaft or on a canyon's floor (BigRideLayout.NearestOpenX). feet is where the rider's feet go (the rest
        /// gap plus RiderRelocation.Lift over the snow). A spot on the far side of a wall or a fence from the
        /// rider (IndoorFloor.WallBetween) only when no other will do. False when none of the 50 spots will.
        /// </summary>
        public static bool TryFind(SnowboardPhysics physics, Vector3 from, Transform rider, Collider[] buffer,
            List<TreeLineTree> trees, float radius, float skin, out Vector3 feet)
        {
            feet = from;
            TerrainGenerator terrain = physics.Terrain;
            double centreX = from.x;
            double courseZ = CourseOrigin.CourseZ(from.z);
            if (terrain != null)
            {
                CourseSection section = CourseMap.SectionAt(courseZ);
                if (section == CourseSection.Couloir) centreX = CourseMap.NearestFloorX(terrain.Seed, from.x, courseZ, RiderRelocation.GullyMargin);
                else if (section == CourseSection.TreeLine) centreX = CourseMap.NearestClearX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.Town) centreX = TownLayout.NearestSafeX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.Boulders && terrain.Features != null && terrain.Features.Sections)
                    centreX = BoulderFieldLayout.NearestCreekX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.Lake && LakeLayout.On(terrain.Features))
                    centreX = LakeLayout.NearestOpenX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.LightShow && LightShowLayout.On(terrain.Features))
                    centreX = LightShowLayout.NearestOpenX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.Resort && ResortLayout.On(terrain.Features))
                    centreX = ResortLayout.NearestOpenX(terrain.Seed, from.x, courseZ);
                else if (section == CourseSection.IceRiver && IceRiverLayout.On(terrain.Features))
                    centreX = IceRiverWood.NearestOpenX(terrain.Seed, from.x, courseZ);
                else if (courseZ < CourseMap.HighCountryZ)
                    centreX = BigRideLayout.NearestOpenX(terrain.Seed, terrain.Features, from.x, courseZ);

                // At a snow tunnel: its floor for one who is in it, past the foot of its side for one who is not
                double beside = SnowTunnelLayout.NearestOpenX(terrain.Seed, terrain.Features, from.x, courseZ, IndoorZone.Tunnel == UnderKind.SnowTunnel);
                if (beside != from.x) centreX = beside;
            }

            int groundMask = physics.GroundMask;
            bool beyond = false, through = terrain != null && IndoorZone.Tunnel == UnderKind.SnowTunnel && SnowTunnelLayout.On(terrain.Features);
            for (int i = 0; i < RiderRelocation.Count; i++)
            {
                RiderRelocation.Spot(i, out float dx, out float dz);
                // Down the couloir and down a canyon the spots follow the floor round its bends (a straight line meets the wall)
                double lineX = terrain != null && dz > 0f ? CourseMap.AlongGully(terrain.Seed, centreX, courseZ, courseZ + dz) : centreX;
                if (terrain != null && dz > 0f) lineX = CanyonLayout.Along(terrain.Seed, terrain.Features, lineX, courseZ, courseZ + dz);
                if (through && dz > 0f && SnowTunnelThrough.TryAlong(terrain.Seed, centreX, courseZ, courseZ + dz, out double inside)) lineX = inside;
                float x = (float)lineX + dx;
                float z = from.z + dz;
                if (!TrySnowAt(x, z, from.y, groundMask, out RaycastHit hit)) continue;
                if (!IsOpen(terrain, hit.point, rider, buffer, trees, true)) continue;
                bool walled = rider != null && IndoorFloor.WallBetween(rider.position, hit.point);
                if (walled && beyond) continue;
                feet = hit.point + Vector3.up * (CrestPop.RestGap(radius, skin, hit.normal.y) + RiderRelocation.Lift);
                if (!walled) return true;
                beyond = true;
            }
            return beyond;
        }
    }
}
