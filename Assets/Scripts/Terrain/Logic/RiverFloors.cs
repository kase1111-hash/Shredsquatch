using System;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What is underfoot on the ice river for somebody who is on one of its two ways down (IceRiverLayout.LevelAt): how far their
    /// floor lies over the height field. The height field itself is the bed, and the snow wherever there is no ice. Pure like the layout; RideLevels
    /// asks it in the world's measure.
    /// </summary>
    public static class RiverFloors
    {
        // Ice no further out of the snow than this counts as snow (m), as IceRiverLayout has it
        private const float LeastRise = 0.02f;

        // On the ramp in, somebody this far under the banks is on the way down it (m)
        private const float OnTheRamp = 1.5f;

        /// <summary>
        /// How far the top of the ice lies over the height field at course (x, z), a hole counted as ice: for what rolls, slides or
        /// flies over it and never goes in. False off the ice.
        /// </summary>
        public static bool TryPlane(int seed, TerrainFeatureSettings s, float x, double z, out float rise)
        {
            if (IceRiverLayout.TryTop(seed, s, x, z, out rise)) return true;
            if (!IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) || !InHole(seed, in p)) return false;
            rise = (float)-IceRiverLayout.BedOffset(seed, p.Cycle, x, p.V);
            if (rise > LeastRise) return true;
            rise = 0f;
            return false;
        }

        /// <summary>True over (or under) a hole in the ice.</summary>
        public static bool OverHole(int seed, TerrainFeatureSettings s, float x, double z)
        {
            return IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) && InHole(seed, in p);
        }

        private static bool InHole(int seed, in RiverPlace p)
        {
            return p.V > IceRiverLayout.SheetFrom && p.V < IceRiverLayout.SheetTo && IceRiverLayout.HoleAt(seed, p.Cycle, p.Lane, p.U, p.V) >= 0;
        }

        /// <summary>
        /// True where something of this radius that rolls down the ramp meets the ice's front edge, straight across the river: it cannot
        /// get on to it, and in under it is no place for what comes down the slope.
        /// </summary>
        public static bool MeetsTheFront(int seed, TerrainFeatureSettings s, float x, double z, float radius)
        {
            return IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) && Math.Abs(p.U) < IceRiverLayout.MouthBankHalf
                && p.V > IceRiverLayout.SheetFrom - Math.Max(0f, radius) && p.V < IceRiverLayout.SheetFrom + FrontDepth;
        }

        // No rock covers more than this in one step (m)
        private const float FrontDepth = 6f;

        /// <summary>
        /// The x at which something rolls that comes down behind another at leadX, beside the ramp in: with that one on the bank it stays up there too, and
        /// is not off down the ramp by itself.
        /// </summary>
        public static float BesideTheRamp(int seed, TerrainFeatureSettings s, float leadX, float x, double z)
        {
            if (!IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) || p.V > IceRiverLayout.SheetFrom + FrontDepth) return x;
            float lead = leadX - p.CentreX, bank = Math.Min(IceRiverLayout.MouthBankHalf, Math.Abs(lead));
            if (Math.Abs(lead) < IceRiverLayout.MouthBankHalf - 1f || Math.Abs(p.U) >= bank && p.U * lead > 0f) return x;
            float share = (float)TerrainFeatures.Smooth(20, IceRiverLayout.RampFrom, p.V);
            return x + (p.CentreX + (lead < 0f ? -bank : bank) - x) * share;
        }

        /// <summary>How far over the ice something that comes down the river flies across a hole in it (m): 0 at both lips, most in the middle. 0 where there is no hole.</summary>
        public static float HopOver(int seed, TerrainFeatureSettings s, float x, double z, float most)
        {
            if (!IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p) || !InHole(seed, in p)) return 0f;
            RiverHole h = IceRiverLayout.Hole(seed, p.Cycle, p.Lane, IceRiverLayout.HoleAt(seed, p.Cycle, p.Lane, p.U, p.V));
            float along = (p.V - h.V) / h.HalfLong;
            return Math.Max(0f, most * (1f - along * along));
        }

        /// <summary>
        /// How far the floor of somebody on level lies over the height field at course (x, z): the ice's top for one on top of it, 0 for everybody
        /// else, and for one on top who is over a hole.
        /// </summary>
        public static float Rise(int seed, TerrainFeatureSettings s, RiverLevel level, float x, double z)
        {
            return level == RiverLevel.Top && IceRiverLayout.TryTop(seed, s, x, z, out float rise) ? rise : 0f;
        }

        /// <summary>
        /// Which way down the river somebody has taken, whose feet are at height y over a height field at groundY: LevelAt, and where that says None, Under
        /// for one who is down on the ramp in, and Top for one beside the river: the banks are level with the ice. None
        /// where the way is still open, above the ramp and below the river's foot.
        /// </summary>
        public static RiverLevel WayAt(int seed, TerrainFeatureSettings s, float x, float y, double z, float groundY)
        {
            RiverLevel level = IceRiverLayout.LevelAt(seed, s, x, y, z, groundY);
            if (level != RiverLevel.None || !IceRiverLayout.TryAt(seed, s, x, z, out RiverPlace p)) return level;
            if (p.V < IceRiverLayout.RampFrom || p.V >= IceRiverLayout.SheetEnd(seed, p.Cycle, p.Lane, p.U)) return RiverLevel.None;

            float rise = (float)-IceRiverLayout.BedOffset(seed, p.Cycle, x, p.V);
            if (rise <= LeastRise) return Math.Abs(p.U) >= IceRiverLayout.MouthBankHalf ? RiverLevel.Top : RiverLevel.None;
            return rise > OnTheRamp && y - groundY < rise - OnTheRamp ? RiverLevel.Under : RiverLevel.None;
        }
    }
}
