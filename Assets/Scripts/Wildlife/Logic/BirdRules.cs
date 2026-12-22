using System;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The birds' rules: which trees hold a flock, when a flock bursts out of its tree, and which
    /// pooled flock goes to the next tree. Distances are metres across the snow (x and z; how
    /// high a tree's crown is does not count), times are seconds.
    /// </summary>
    public static class BirdRules
    {
        #region Flushing

        /// <summary>A perched flock bursts out once the rider is this close to its tree.</summary>
        public const float FlushRange = 26f;

        /// <summary>... or once the rider is going to pass this close to it ...</summary>
        public const float PassRange = 18f;

        /// <summary>... within this many seconds, going on as it is (a fast rider flushes the birds sooner).</summary>
        public const float PassLookAhead = 1f;

        /// <summary>A throw landing this close to the tree flushes its flock.</summary>
        public const float ShotRange = 10f;

        /// <summary>The Sasquatch this close to the tree flushes its flock.</summary>
        public const float SasquatchRange = 40f;

        #endregion

        #region Finding trees

        /// <summary>How often the trees ahead are looked through for birds.</summary>
        public const float ScanInterval = 0.2f;

        /// <summary>The trees looked through lie around a point this far ahead of the rider (standing still) ...</summary>
        public const float ProbeNear = 30f;

        /// <summary>... and this far at speed.</summary>
        public const float ProbeFar = 60f;

        /// <summary>The radius looked through around that point.</summary>
        public const float ProbeRadius = 35f;

        /// <summary>Flocks in the pool: at most this many are out at once.</summary>
        public const int PoolSize = 4;

        /// <summary>Birds in a flock.</summary>
        public const int MinFlock = 5;
        public const int MaxFlock = 8;

        /// <summary>The share of trees with a flock, by zone: the gentle top of the mountain is the liveliest.</summary>
        public const double TutorialChance = 0.25;
        public const double ForestChance = 0.12;
        public const double ExtremeChance = 0.10;

        /// <summary>The high country's tree line has a tall tree every few metres, so far fewer of them hold birds.</summary>
        public const double TreeLineChance = 0.03;

        /// <summary>Where the zones start down the slope, metres (the terrain's own Forest and Extreme lines).</summary>
        public const double ForestStartZ = 2000;
        public const double ExtremeStartZ = 5000;

        /// <summary>
        /// A flock is only perched on a tree the camera cannot see, or that is at least this far
        /// from it: further away a perched bird is a speck in a dark crown, so it never seems to
        /// pop in.
        /// </summary>
        public const float QuietPerchDistance = 50f;

        /// <summary>A flock is never perched where the rider would flush it within this much more range ...</summary>
        public const float PerchRangeMargin = 4f;

        /// <summary>... or this much more time: a flock bursts from a tree the rider is coming to, not from thin air.</summary>
        public const float PerchTimeMargin = 0.5f;

        #endregion

        #region Flight

        /// <summary>A burst flock is gone this long after it left its tree ...</summary>
        public const float FlightSeconds = 5f;

        /// <summary>... or sooner, once it has been flying this long and the camera no longer sees it ...</summary>
        public const float MinFlightSeconds = 1.5f;

        /// <summary>... or is this far from the camera.</summary>
        public const float LeaveDistance = 60f;

        #endregion

        /// <summary>The share of trees with a flock at z metres down the slope.</summary>
        public static double TreeChance(double z)
        {
            if (z < ForestStartZ) return TutorialChance;
            if (z < ExtremeStartZ) return ForestChance;
            if (z > WildlifeRules.LimitZ && WildlifeRange.Contains(z)) return TreeLineChance;
            return ExtremeChance;
        }

        /// <summary>
        /// Does the tree at z hold a flock? roll is the tree's own roll (Roll of its cells, salt
        /// WildlifeRules.SaltBirdTree), so a tree is the same all run. Birds keep to the same
        /// stretches of the course as every animal.
        /// </summary>
        public static bool TreeHasFlock(double roll, double z)
        {
            if (!WildlifeRange.Contains(z)) return false;
            return roll < TreeChance(z);
        }

        /// <summary>How many birds a flock has, from its tree's roll with salt WildlifeRules.SaltBirdFlock.</summary>
        public static int FlockSize(double roll)
        {
            int size = MinFlock + (int)Math.Floor(roll * (MaxFlock - MinFlock + 1));
            return size < MinFlock ? MinFlock : (size > MaxFlock ? MaxFlock : size);
        }

        /// <summary>
        /// A flock's own seed (where its birds sit, which way each flies, how each beats its
        /// wings), from its tree's roll with salt WildlifeRules.SaltBirdChance.
        /// </summary>
        public static int FlockSeed(double roll)
        {
            return (int)(roll * 2147483647.0);
        }

        /// <summary>A tree's cell along x or z for its rolls: half a metre, so a tree keeps its rolls wherever its trunk is measured.</summary>
        public static int TreeCell(double coordinate)
        {
            return (int)Math.Floor(coordinate * 2.0);
        }

        /// <summary>One number per tree (its two cells), to remember the trees that have had their flock.</summary>
        public static long TreeKey(double x, double z)
        {
            return ((long)TreeCell(x) << 32) | (uint)TreeCell(z);
        }

        /// <summary>How far ahead of the rider the trees are looked through: further the faster it goes.</summary>
        public static float ProbeAhead(float speed)
        {
            float ahead = ProbeNear + (speed > 0f ? speed : 0f);
            return ahead > ProbeFar ? ProbeFar : ahead;
        }

        /// <summary>
        /// The closest a rider comes to a point within seconds, going on as it is. (dx, dz) is
        /// the point seen from the rider, (vx, vz) the rider's velocity.
        /// </summary>
        public static float PassDistance(float dx, float dz, float vx, float vz, float seconds)
        {
            float speedSquared = vx * vx + vz * vz;
            float t = speedSquared > 1e-6f ? (dx * vx + dz * vz) / speedSquared : 0f;
            if (t < 0f) t = 0f;
            else if (t > seconds) t = seconds;

            float ex = dx - vx * t;
            float ez = dz - vz * t;
            return MathF.Sqrt(ex * ex + ez * ez);
        }

        /// <summary>
        /// Does the rider flush a tree's flock? (dx, dz) is the tree seen from the rider, (vx, vz)
        /// the rider's velocity: within FlushRange, or about to pass within PassRange.
        /// </summary>
        public static bool RiderFlushes(float dx, float dz, float vx, float vz)
        {
            if (dx * dx + dz * dz <= FlushRange * FlushRange) return true;
            return PassDistance(dx, dz, vx, vz, PassLookAhead) <= PassRange;
        }

        /// <summary>Does a throw that landed (dx, dz) from the tree flush its flock?</summary>
        public static bool ShotFlushes(float dx, float dz)
        {
            return dx * dx + dz * dz <= ShotRange * ShotRange;
        }

        /// <summary>Does the Sasquatch, (dx, dz) from the tree, flush its flock?</summary>
        public static bool SasquatchFlushes(float dx, float dz)
        {
            return dx * dx + dz * dz <= SasquatchRange * SasquatchRange;
        }

        /// <summary>
        /// May a flock be perched on a tree (dx, dz) from the rider, going (vx, vz)? Not if the
        /// rider would flush it at once, nor a moment later.
        /// </summary>
        public static bool CanPerch(float dx, float dz, float vx, float vz)
        {
            float range = FlushRange + PerchRangeMargin;
            if (dx * dx + dz * dz <= range * range) return false;
            return PassDistance(dx, dz, vx, vz, PassLookAhead + PerchTimeMargin) > PassRange;
        }

        /// <summary>
        /// Which pooled flock goes to the next tree: the one that has been gone (Flown) longest.
        /// since[i] is flock i's stamp from when it took up its state (Stamp; never used:
        /// float.MinValue, as early as can be). With force (a scripted spawn) and none gone, the
        /// flock that has been flying longest is taken, then the one perched longest. -1: none
        /// may be taken.
        /// </summary>
        public static int PickSlot(BirdState[] states, float[] since, bool force)
        {
            int pick = Oldest(states, since, BirdState.Flown);
            if (pick >= 0 || !force) return pick;

            pick = Oldest(states, since, BirdState.Bursting);
            return pick >= 0 ? pick : Oldest(states, since, BirdState.Perched);
        }

        /// <summary>
        /// Flock slot has just taken up its state (perched, burst out of its tree, gone): its
        /// stamp goes one past the latest in since. A clock would give flocks that change in the
        /// same frame (several scripted spawns), or while the game is paused or at the title, the
        /// same stamp, and PickSlot would then take the first of them every time; this keeps them
        /// in the order they changed.
        /// </summary>
        public static void Stamp(float[] since, int slot)
        {
            float latest = float.MinValue;
            for (int i = 0; i < since.Length; i++)
            {
                if (since[i] > latest) latest = since[i];
            }
            since[slot] = latest > float.MinValue ? latest + 1f : 0f;
        }

        private static int Oldest(BirdState[] states, float[] since, BirdState state)
        {
            int pick = -1;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i] != state) continue;
                if (pick < 0 || since[i] < since[pick]) pick = i;
            }
            return pick;
        }
    }
}
