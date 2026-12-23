using System;
using Shredsquatch.Art;

namespace Shredsquatch.Modes
{
    /// <summary>A lesser rock behind an avalanche boulder: metres right of and down the slope from it, its size and shape.</summary>
    public struct AvalancheFollower
    {
        public float X, Z;
        public float Radius;
        public int Variant;
    }

    /// <summary>
    /// The smaller rocks that come down in the track of each of the avalanche's boulders. For looks alone:
    /// each keeps wholly inside the width its boulder sweeps, so the gaps of a wave stay as wide as AvalancheSim
    /// leaves them. The same boulder always brings the same ones. Engine-free.
    /// </summary>
    public static class AvalancheFollowers
    {
        /// <summary>The most a boulder brings; it always brings one.</summary>
        public const int Most = 3;

        /// <summary>Their radius (m), and how far behind the boulder's middle the first comes, and each further one after it (m).</summary>
        public const float MinRadius = 0.35f, MaxRadius = 0.9f, FirstBehind = 3f, Step = 1.5f;

        /// <summary>How many rocks follow a boulder, 1 to Most.</summary>
        public static int Count(int boulder)
        {
            var random = new ArtRandom(boulder * 7 + 1);
            return random.Range(1, Most + 1);
        }

        /// <summary>The kth of them (from 1), about where the boulder is now.</summary>
        public static AvalancheFollower Of(in Boulder boulder, int k)
        {
            var random = new ArtRandom(boulder.Id * 131 + k * 17);
            random.Next();
            float radius = random.Range(MinRadius, MaxRadius) * (1f - 0.18f * (k - 1));
            radius = Math.Max(MinRadius, radius);
            float room = Math.Max(0f, boulder.Radius - radius);
            return new AvalancheFollower
            {
                // To one side and then the other
                X = room * random.Range(0.3f, 1f) * (((boulder.Id + k) & 1) == 0 ? 1f : -1f),
                Z = -(FirstBehind + (k - 1) * Step + (boulder.Radius - AvalancheSim.MinRadius) + random.Range(0f, 0.6f)),
                Radius = radius,
                Variant = boulder.Id * 3 + k * 3 + 1
            };
        }
    }
}
