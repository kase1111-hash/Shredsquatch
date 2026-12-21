using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>Everything a rider needs to start down the slope.</summary>
    public struct NpcSpawnPlan
    {
        public NpcArchetype Archetype;

        /// <summary>Which spawn of the run this is (seeds the rider's rolls).</summary>
        public int Serial;

        public float X;
        public float Z;
        public float Speed;

        /// <summary>Speed against the player's to start with, its archetype's pace included (see NpcSpawnRules.RideFactor).</summary>
        public float SpeedFactor;

        /// <summary>Speed against the player's once an overtaker is well ahead of the player, pace included.</summary>
        public float CruiseFactor;

        /// <summary>Came from behind the player to overtake.</summary>
        public bool FromBehind;

        /// <summary>The side (+1 toward +X, -1 toward -X) an overtaker passes the player on.</summary>
        public float PassSide;

        /// <summary>Boarders: right foot forward.</summary>
        public bool Goofy;

        /// <summary>How wide its S-turns swing (metres either side) and where in the rhythm it starts.</summary>
        public float Amplitude;
        public float Phase;

        /// <summary>
        /// Where the rider pulls up and stops, world z. 0 (unset) means NpcSpawnRules.StopZ (the roaming
        /// riders, short of the glacier); the business mogul's is his section's MogulRules.StopZ.
        /// </summary>
        public float StopZ;
    }

    /// <summary>
    /// Where, when and how fast the riders join and leave the slope. z is world metres downhill
    /// (the run starts near z = 0); rolls are in [0, 1).
    /// </summary>
    public static class NpcSpawnRules
    {
        public const int MaxActive = 4;

        /// <summary>No riders before the player has come this far down.</summary>
        public const float StartZ = 300f;

        /// <summary>No rider is ever placed past this: the glacier starts 200 m further down.</summary>
        public const float LimitZ = (float)(GlacierLayout.StartZ - GlacierLayout.FeatureMargin);

        /// <summary>Riders that reach the bottom of the snow pull up here, short of the limit.</summary>
        public const float StopZ = LimitZ - 12f;

        /// <summary>A rider ahead needs at least this much slope before StopZ to be worth placing.</summary>
        public const float AheadRoom = 120f;

        public const float AheadMin = 80f;
        public const float AheadMax = 200f;
        public const float BehindMin = 60f;
        public const float BehindMax = 110f;

        /// <summary>How often a rider comes from behind to overtake, when it may come from ahead too.</summary>
        public const float BehindChance = 0.35f;

        /// <summary>Riders ride at these times the player's speed (overtakers and fleeing riders faster).</summary>
        public const float SlowestFactor = 0.8f;
        public const float FastestFactor = 1.1f;
        public const float OvertakeFactor = 1.12f;

        /// <summary>Riders further than this from the player leave.</summary>
        public const float DespawnDistance = 350f;

        /// <summary>Riders this far behind the player leave unless they are catching up.</summary>
        public const float FarBehind = 130f;

        /// <summary>Riders this far behind the player leave even when catching up.</summary>
        public const float LostBehind = 200f;

        /// <summary>A new rider keeps at least this far from the others.</summary>
        public const float MinGap = 30f;

        /// <summary>The fog lets this fraction of a colour through where a new rider may appear.</summary>
        public const float HiddenTransmittance = 0.3f;

        /// <summary>How many riders the slope wants at z: a couple at first, then up to MaxActive.</summary>
        public static int DesiredCount(float playerZ)
        {
            if (playerZ < StartZ || playerZ > StopZ - 40f) return 0;
            if (playerZ < 1200f) return 2;
            if (playerZ < 3000f) return 3;
            return MaxActive;
        }

        /// <summary>
        /// A quiet moment to build the riders' bodies ahead of time: not riding (the title, a
        /// pause, the results) or riding where no rider joins (the first StartZ metres).
        /// </summary>
        public static bool CanWarmUp(bool riding, float playerZ)
        {
            return !riding || DesiredCount(playerZ) == 0;
        }

        /// <summary>
        /// The distance at which exponential-squared fog of this density leaves HiddenTransmittance
        /// of a colour: past it a new rider appears without popping in. No fog hides nothing.
        /// </summary>
        public static float FogHiddenDistance(float fogDensity)
        {
            if (fogDensity <= 0f) return float.MaxValue;
            return MathF.Sqrt(-MathF.Log(HiddenTransmittance)) / fogDensity;
        }

        /// <summary>
        /// The window ahead of the player where a rider may appear out of sight: AheadMin..AheadMax
        /// metres, starting no nearer than hiddenBeyond when the rider would be in view. False when
        /// none of it is hidden by the fog (then only a spawn outside the view will do).
        /// </summary>
        public static bool FoggedAheadWindow(float hiddenBeyond, out float min, out float max)
        {
            min = Math.Max(AheadMin, hiddenBeyond);
            max = AheadMax;
            return min <= max;
        }

        /// <summary>A spawn z ahead (window min..max, kept within AheadMin..AheadMax) or behind the player, from a roll.</summary>
        public static float SpawnZ(float playerZ, bool behind, float aheadMin, float aheadMax, double roll)
        {
            float u = Unit(roll);
            if (behind) return playerZ - (BehindMin + (BehindMax - BehindMin) * u);

            aheadMin = Clamp(aheadMin, AheadMin, AheadMax);
            aheadMax = Clamp(aheadMax, aheadMin, AheadMax);
            return playerZ + aheadMin + (aheadMax - aheadMin) * u;
        }

        /// <summary>May a rider be placed at z? Never before StartZ, never past the glacier limit.</summary>
        public static bool IsValidSpawnZ(float z, bool behind)
        {
            if (float.IsNaN(z) || z < StartZ) return false;
            float last = behind ? StopZ : StopZ - AheadRoom;
            return z <= last && z <= LimitZ;
        }

        /// <summary>
        /// Sideways offset from the player's line for a new rider: overtakers come close past
        /// (3-14 m), riders ahead are spread over the snow (6-40 m), either side.
        /// </summary>
        public static float LateralOffset(bool behind, double roll)
        {
            float u = Unit(roll);
            float side = u < 0.5f ? -1f : 1f;
            float f = u < 0.5f ? u * 2f : u * 2f - 1f;
            return side * (behind ? 3f + 11f * f : 6f + 34f * f);
        }

        /// <summary>
        /// Speed against the player's: riders ahead ride a little slower (0.80-0.95) so the
        /// player catches them; overtakers a lot faster (1.15-1.30).
        /// </summary>
        public static float SpeedFactor(bool behind, double roll)
        {
            float u = Unit(roll);
            return behind ? 1.15f + 0.15f * u : 0.80f + 0.15f * u;
        }

        /// <summary>The speed factor a rider settles to once it is ahead of the player (0.92-1.04).</summary>
        public static float CruiseFactor(double roll)
        {
            return 0.92f + 0.12f * Unit(roll);
        }

        /// <summary>
        /// A rider's speed against the player's: a rolled factor times its archetype's pace, kept
        /// around the player's (SlowestFactor..FastestFactor); an overtaker stays at least
        /// OvertakeFactor so it really does come past.
        /// </summary>
        public static float RideFactor(float factor, float pace, bool overtaking)
        {
            float f = factor * pace;
            return overtaking ? Math.Max(f, OvertakeFactor) : Clamp(f, SlowestFactor, FastestFactor);
        }

        /// <summary>
        /// Should the rider leave? Too far away, or far behind the player (aheadOfPlayer &lt; 0)
        /// and not catching up (closingSpeed: how fast the gap shrinks, m/s).
        /// </summary>
        public static bool ShouldDespawn(float distance, float aheadOfPlayer, float closingSpeed)
        {
            if (distance > DespawnDistance) return true;
            if (aheadOfPlayer < -LostBehind) return true;
            return aheadOfPlayer < -FarBehind && closingSpeed <= 0.5f;
        }

        private static float Unit(double roll)
        {
            if (double.IsNaN(roll) || roll < 0) return 0f;
            return roll >= 1 ? 0.999999f : (float)roll;
        }

        private static float Clamp(float value, float min, float max)
        {
            return value < min ? min : value > max ? max : value;
        }
    }
}
