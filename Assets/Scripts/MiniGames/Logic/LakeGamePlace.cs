using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.MiniGames
{
    /// <summary>
    /// The ice fishing's hole on the frozen lake, one to a lake, beside the lower fishers' village: where the rider can
    /// stop and drop a line in. The mat lies at the foot of a strip of snow to brake on (LakeAreaKind.FishingApron),
    /// the hole is down and to one side of it (FishingSpot), out of the way of who rides on. Engine-free.
    /// </summary>
    public static class LakeGamePlace
    {
        /// <summary>From the hole to the mat: to the side (toward MiniGamePlace.Side) and up the lake to its upper and its lower edge (m).</summary>
        public const double MatAside = 14, MatFromHole = 17, MatLength = 4;

        /// <summary>The hole, from its place's upper edge (m).</summary>
        private const double HoleIn = 5;

        /// <summary>The mat takes a rider this far above its upper edge and below its lower one, and right across the snow (m).</summary>
        public const double MatAbove = 12, MatBelow = 5;

        /// <summary>
        /// Who fishes looks back up over the ice, at the village's lamps with the mountain behind them: degrees from
        /// straight down the lake, toward the side the mat is not on.
        /// </summary>
        public const float Facing = 143f;

        /// <summary>The next one at or below course z in the rider's own lane, no more than `ahead` metres off.</summary>
        public static bool TryNext(int seed, TerrainFeatureSettings s, float x, double z, double ahead, out MiniGamePlace place)
        {
            place = default;
            if (!LakeLayout.On(s) || float.IsNaN(x) || float.IsInfinity(x) || !(z + ahead >= CourseMap.HighCountryZ)) return false;

            int lane = LakeLayout.LaneOf(x), cycle = Math.Max(0, CourseMap.CycleOf(z));
            if (!At(seed, cycle, lane, out place)) return false;
            if (z > place.MatToZ && !At(seed, cycle + 1, lane, out place)) return false;
            if (place.MatFromZ - z <= ahead) return true;
            place = default;
            return false;
        }

        /// <summary>The one on this lake.</summary>
        public static bool At(int seed, int cycle, int lane, out MiniGamePlace place)
        {
            place = default;
            if (!LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.FishingApron, 0, out LakeArea apron)
                || !LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.FishingSpot, 0, out LakeArea spot)) return false;

            double hole = spot.StartZ + HoleIn, mat = hole - MatFromHole;
            int side = apron.CentreX > spot.CentreX ? 1 : -1;
            place = new MiniGamePlace
            {
                Cycle = cycle, Lane = lane, Side = side, X = (float)spot.CentreX, Z = hole, Yaw = -side * Facing,
                MatFromX = (float)(apron.CentreX - apron.HalfWidth), MatToX = (float)(apron.CentreX + apron.HalfWidth),
                MatFromZ = mat - MatAbove, MatToZ = mat + MatLength + MatBelow
            };
            return true;
        }
    }
}
