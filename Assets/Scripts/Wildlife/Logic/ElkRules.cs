using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Wildlife
{
    /// <summary>
    /// The elk herds' numbers: how close the rider (a throw, the Sasquatch) has to come before a
    /// herd looks up or scatters, how big a herd is and how it stands, and which ways its elk run
    /// when it breaks. Distances are metres across the snow, angles are degrees about +Y from +Z
    /// (0 straight downhill, 90 across to +X, 180 straight uphill), like Quaternion.Euler(0, yaw, 0).
    /// </summary>
    public static class ElkRules
    {
        /// <summary>The rider this close to the nearest elk: the herd lifts its heads and watches it go by.</summary>
        public const float WatchRange = 110f;

        /// <summary>The rider this close to the nearest elk: the herd breaks and runs.</summary>
        public const float ScatterRange = 32f;

        /// <summary>The Sasquatch this close to the nearest elk: the herd breaks and runs.</summary>
        public const float SasquatchRange = 70f;

        /// <summary>A throw landing this close to any elk (a near miss): the herd breaks and runs.</summary>
        public const float NearMissRange = 10f;

        /// <summary>A watching herd goes back to grazing once the rider has been this far away for CalmSeconds.</summary>
        public const float CalmRange = 135f;
        public const float CalmSeconds = 3f;

        /// <summary>A natural herd: one bull and 2-4 cows.</summary>
        public const int MinHerd = 3;
        public const int MaxHerd = 5;

        /// <summary>Natural herds out at once.</summary>
        public const int MaxAlive = 2;

        /// <summary>How far apart the elk of a herd stand: never closer than SpacingMin, each near another.</summary>
        public const float SpacingMin = 3f;
        public const float SpacingMax = 7f;

        /// <summary>Fastest and slowest gallop of a fleeing elk, metres a second.</summary>
        public const float GallopMin = 12f;
        public const float GallopMax = 16f;

        /// <summary>
        /// Degrees between neighbouring elk's headings when a herd scatters (closer when the threat
        /// beside or below the herd leaves less room: FanSpread).
        /// </summary>
        public const float SpreadMin = 30f;
        public const float SpreadMax = 60f;

        /// <summary>The widest a scattering herd fans out, degrees from its first heading to its last.</summary>
        public const float FanMax = 150f;

        /// <summary>
        /// No scattering elk is sent more than this many degrees off straight away from the threat
        /// (a moment's dodge round a tree, ElkHerd.Probe, may turn it further for half a second).
        /// </summary>
        public const float AwayLimit = 85f;

        /// <summary>
        /// No scattering elk is sent further than this from straight downhill, whatever the threat:
        /// they run across or down, not up (a moment's dodge round a tree may turn one further).
        /// </summary>
        public const float UphillLimit = 110f;

        /// <summary>How long a fleeing elk runs before it leaves (sooner once nobody sees it), seconds.</summary>
        public const float RunMin = 6f;
        public const float RunMax = 10f;

        /// <summary>A herd of count elk as asked for by a script: 1 to MaxHerd.</summary>
        public static int ClampCount(int count)
        {
            return Math.Clamp(count, 1, MaxHerd);
        }

        /// <summary>The elk at index in a herd of count: the first is the bull when there are at least two.</summary>
        public static CritterKind KindOf(int index, int count)
        {
            return index == 0 && count >= 2 ? CritterKind.ElkBull : CritterKind.ElkCow;
        }

        /// <summary>How many elk a natural herd has, from a roll in [0, 1): MinHerd to MaxHerd.</summary>
        public static int HerdSize(double roll)
        {
            int size = MinHerd + (int)Math.Floor(Unit(roll) * (MaxHerd - MinHerd + 1));
            return Math.Clamp(size, MinHerd, MaxHerd);
        }

        /// <summary>One elk's gallop, metres a second, from a roll in [0, 1).</summary>
        public static float GallopSpeed(double roll)
        {
            return Lerp(GallopMin, GallopMax, roll);
        }

        /// <summary>How long one elk runs before it leaves, seconds, from a roll in [0, 1).</summary>
        public static float RunSeconds(double roll)
        {
            return Lerp(RunMin, RunMax, roll);
        }

        /// <summary>
        /// Does the herd break? The rider within ScatterRange of the nearest elk, or the Sasquatch
        /// within SasquatchRange (pass float.MaxValue for one that is not out).
        /// </summary>
        public static bool Scatters(float riderDistance, float sasquatchDistance)
        {
            return riderDistance <= ScatterRange || sasquatchDistance <= SasquatchRange;
        }

        /// <summary>A throw that landed distance metres from the nearest elk was close enough to scare the herd.</summary>
        public static bool IsNearMiss(float distance)
        {
            return distance <= NearMissRange;
        }

        /// <summary>
        /// Degrees between neighbouring headings for a herd of count, from a roll in [0, 1): SpreadMin
        /// to SpreadMax, narrowed for a big herd so the whole fan stays within FanMax.
        /// </summary>
        public static float Spread(double roll, int count)
        {
            float widest = count > 1 ? Math.Min(SpreadMax, FanMax / (count - 1)) : SpreadMax;
            return SpreadMin + (float)Unit(roll) * (widest - SpreadMin);
        }

        /// <summary>
        /// The way from a threat to the herd, degrees: the way straight away from it. A threat on
        /// top of the herd gives fallbackYaw.
        /// </summary>
        public static float AwayYaw(float dx, float dz, float fallbackYaw)
        {
            if (dx * dx + dz * dz < 0.01f) return Wrap180(fallbackYaw);
            return (float)(Math.Atan2(dx, dz) * (180.0 / Math.PI));
        }

        /// <summary>
        /// Degrees between neighbouring headings of a scattering herd of count: spread, narrowed
        /// only when the fan would be wider than the room between AwayLimit and UphillLimit (a
        /// threat beside or below the herd), so that every elk still runs away from it and none
        /// runs up the slope.
        /// </summary>
        public static float FanSpread(float awayYaw, int count, float spread)
        {
            if (count < 2) return spread;
            Room(Wrap180(awayYaw), out float lowest, out float highest);
            return Math.Min(spread, (highest - lowest) / (count - 1));
        }

        /// <summary>
        /// The first (leftmost, lowest) heading of a scattering herd's fan, degrees: the fan of
        /// count headings FanSpread apart faces away from the threat (awayYaw), turned off an
        /// uphill line toward across the slope, and every heading in it stays within AwayLimit of
        /// awayYaw and within UphillLimit of straight downhill. Heading k of the fan is
        /// FanStart + k * FanSpread.
        /// </summary>
        public static float FanStart(float awayYaw, int count, float spread)
        {
            float away = Wrap180(awayYaw);
            float width = FanSpread(away, count, spread) * Math.Max(0, count - 1);

            // The middle runs away, but no further uphill than UphillLimit: across the slope
            float middle = Math.Clamp(away, -UphillLimit, UphillLimit);

            // ...and the whole fan keeps away from the threat and off the uphill line, as near
            // that middle as it can
            Room(away, out float lowest, out float highest);
            return Math.Clamp(middle - 0.5f * width, lowest, Math.Max(lowest, highest - width));
        }

        /// <summary>
        /// Headings for every elk of a scattering herd, degrees in (-180, 180]: the fan from
        /// FanStart, handed out by where each elk stands across the way it runs, so the elk on the
        /// left take the left of the fan and nobody crosses another's path. lateral[i] is elk i's
        /// offset to the right of the away line (any origin); headings[i] is filled for i below count.
        /// </summary>
        public static void Scatter(float awayYaw, int count, float spread, float[] lateral, float[] headings)
        {
            float start = FanStart(awayYaw, count, spread);
            float step = FanSpread(awayYaw, count, spread);
            for (int i = 0; i < count; i++)
            {
                // Its place from the left: how many stand left of it (ties by order)
                int rank = 0;
                for (int j = 0; j < count; j++)
                {
                    if (lateral[j] < lateral[i] || (lateral[j] == lateral[i] && j < i)) rank++;
                }
                headings[i] = Wrap180(start + rank * step);
            }
        }

        /// <summary>How far to the right of a line heading yaw degrees the point (dx, dz) from it lies.</summary>
        public static float Lateral(float yaw, float dx, float dz)
        {
            double radians = yaw * (Math.PI / 180.0);
            return (float)(dx * Math.Cos(radians) - dz * Math.Sin(radians));
        }

        /// <summary>
        /// Where the elk of a herd of count stand, metres from its middle: no two closer than
        /// SpacingMin, each within SpacingMax of another, the whole herd centred on (0, 0).
        /// Deterministic: the same seed and key give the same herd. dx and dz are filled for i below count.
        /// </summary>
        public static void Arrange(int count, int seed, int key, float[] dx, float[] dz)
        {
            if (count <= 0) return;
            dx[0] = 0f;
            dz[0] = 0f;

            for (int i = 1; i < count; i++)
            {
                int anchor = Math.Min(i - 1, (int)(Roll(seed, key, 4 * i) * i));
                double angle = Roll(seed, key, 4 * i + 1) * 2.0 * Math.PI;
                float reach = Lerp(SpacingMin + 0.5f, SpacingMax, Roll(seed, key, 4 * i + 2));
                bool placed = false;

                // Round the anchor until there is room, then round the last one placed, further out
                for (int attempt = 0; attempt < 14 && !placed; attempt++)
                {
                    int from = attempt < 7 ? anchor : i - 1;
                    float distance = attempt < 7 ? reach : SpacingMax;
                    double a = angle + attempt * (2.0 * Math.PI / 7.0);
                    float x = dx[from] + distance * (float)Math.Sin(a);
                    float z = dz[from] + distance * (float)Math.Cos(a);
                    if (!HasRoom(x, z, i, dx, dz)) continue;

                    dx[i] = x;
                    dz[i] = z;
                    placed = true;
                }

                if (!placed)
                {
                    // Never in practice: in a row off to the side
                    dx[i] = dx[i - 1] + SpacingMax;
                    dz[i] = dz[i - 1];
                }
            }

            float cx = 0f;
            float cz = 0f;
            for (int i = 0; i < count; i++)
            {
                cx += dx[i];
                cz += dz[i];
            }
            cx /= count;
            cz /= count;
            for (int i = 0; i < count; i++)
            {
                dx[i] -= cx;
                dz[i] -= cz;
            }
        }

        /// <summary>The way elk index of a herd faces, degrees: the herd's facing, turned by up to jitter either way.</summary>
        public static float MemberYaw(float herdYaw, float jitter, int seed, int key, int index)
        {
            return Wrap180(herdYaw + (float)(Roll(seed, key, 4 * index + 3) * 2.0 - 1.0) * jitter);
        }

        /// <summary>An angle in degrees brought into (-180, 180].</summary>
        public static float Wrap180(float degrees)
        {
            float wrapped = degrees % 360f;
            if (wrapped > 180f) wrapped -= 360f;
            else if (wrapped <= -180f) wrapped += 360f;
            return wrapped;
        }

        /// <summary>The shortest turn from one angle to another, degrees in (-180, 180].</summary>
        public static float DeltaAngle(float from, float to)
        {
            return Wrap180(to - from);
        }

        // The headings an elk running from a threat that way may take: within AwayLimit of away
        // and within UphillLimit of straight downhill. With the threat below the herd, that is
        // across the slope on away's own side (straight below counts as the +X side)
        private static void Room(float away, out float lowest, out float highest)
        {
            lowest = Math.Max(away - AwayLimit, -UphillLimit);
            highest = Math.Min(away + AwayLimit, UphillLimit);
        }

        // True when (x, z) keeps SpacingMin from every elk placed before index
        private static bool HasRoom(float x, float z, int index, float[] dx, float[] dz)
        {
            float gap = SpacingMin * SpacingMin;
            for (int j = 0; j < index; j++)
            {
                float ox = x - dx[j];
                float oz = z - dz[j];
                if (ox * ox + oz * oz < gap) return false;
            }
            return true;
        }

        private static double Roll(int seed, int key, int index)
        {
            return TerrainFeatures.U01(seed, key, index, WildlifeRules.SaltElkHerd);
        }

        private static float Lerp(float from, float to, double roll)
        {
            return from + (to - from) * (float)Unit(roll);
        }

        private static double Unit(double roll)
        {
            if (double.IsNaN(roll) || roll < 0.0) return 0.0;
            return roll >= 1.0 ? 0.999999 : roll;
        }
    }
}
