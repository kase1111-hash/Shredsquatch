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
        /// Where the rider pulls up and stops, on the course. 0 (unset) means NpcSpawnRules.StopZ (the roaming
        /// riders, short of the glacier); a rider in the high country stops at its zone's NpcZone.StopZ,
        /// the business mogul at his section's MogulRules.StopZ.
        /// </summary>
        public float StopZ;

        /// <summary>The fastest the rider may go, m/s; 0 (unset) means NpcSteering.MaxSpeed.</summary>
        public float TopSpeed;

        /// <summary>
        /// A patroller posted at the top of a section (PatrolRules) stands where it is put, turned Heading
        /// radians off the fall line, and warns whoever comes. Post is which section.
        /// </summary>
        public bool Posted;
        public int Post;
        public float Heading;
    }

    /// <summary>
    /// Where, when and how fast the riders join and leave the slope. z is world metres downhill
    /// (the run starts near z = 0); rolls are in [0, 1).
    /// </summary>
    public static class NpcSpawnRules
    {
        /// <summary>
        /// The most roaming riders at once, and the most where the light tree line is drawn (phones, the
        /// lowest quality level): each is a skinned mesh of a few surfaces.
        /// </summary>
        public const int MaxActive = 7;
        public const int MaxActiveLight = 5;

        /// <summary>
        /// Places kept for those the slope does not roll for, so that no crowd of roaming riders ever
        /// keeps them away: the business mogul's one, and the ski patrol's.
        /// </summary>
        public const int MogulSlots = 1;
        public const int PatrolSlots = 2;
        public const int PatrolSlotsLight = 2;

        /// <summary>Every place there is: the roaming riders' first, then the mogul's, then the patrol's.</summary>
        public const int Slots = MaxActive + MogulSlots + PatrolSlots;
        public const int MogulSlot = MaxActive;
        public const int FirstPatrolSlot = MogulSlot + MogulSlots;

        /// <summary>No riders before the player has come this far down.</summary>
        public const float StartZ = 300f;

        /// <summary>No rider is ever placed past this: the glacier starts 200 m further down.</summary>
        public const float LimitZ = (float)(GlacierLayout.StartZ - GlacierLayout.FeatureMargin);

        /// <summary>Riders that reach the bottom of the snow pull up here, short of the limit.</summary>
        public const float StopZ = LimitZ - 12f;

        /// <summary>A rider ahead needs at least this much slope before StopZ to be worth placing.</summary>
        public const float AheadRoom = 120f;

        public const float AheadMin = 80f;
        public const float AheadMax = 300f;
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

        /// <summary>The next rider joins this long after the last, seconds.</summary>
        public const float GapMin = 2f;
        public const float GapMax = 5f;

        /// <summary>
        /// Riders well ahead wait for the player: from WaitFrom metres ahead they ease off, up to
        /// WaitMost slower at WaitFull, so the slope is a place the player catches people up on.
        /// </summary>
        public const float WaitFrom = 40f;
        public const float WaitFull = 200f;
        public const float WaitMost = 0.35f;

        /// <summary>The fog lets this fraction of a colour through where a new rider may appear.</summary>
        public const float HiddenTransmittance = 0.3f;

        /// <summary>
        /// How many roaming riders the mountain above the high country wants at course z: a few at first, then up
        /// to MaxActive, never more than most (MaxActive, or MaxActiveLight on a phone).
        /// </summary>
        public static int DesiredCount(float playerZ, int most = MaxActive)
        {
            if (!(playerZ >= StartZ) || playerZ > StopZ - 40f) return 0;
            if (playerZ < 1200f) return Math.Min(3, most);
            return Math.Min(playerZ < 3000f ? 5 : MaxActive, most);
        }

        /// <summary>
        /// How many roaming riders the course wants round a player at course z, in the high country's
        /// zones too (NpcZones). A phone has one fewer in a zone, never none.
        /// </summary>
        public static int DesiredOnCourse(double playerZ, int most = MaxActive)
        {
            if (playerZ < CourseMap.HighCountryZ - NpcZones.Approach) return DesiredCount((float)playerZ, most);
            if (!NpcZones.TryGetZone(playerZ, out NpcZone zone) && !NpcZones.TryGetZone(playerZ + NpcZones.Approach, out zone)) return 0;
            return most >= MaxActive ? zone.Count : Math.Max(1, zone.Count - 1);
        }

        /// <summary>
        /// May a roaming rider be placed at course z, and where does it pull up? Above the high country
        /// as IsValidSpawnZ; in the high country only in a zone, with AheadRoom before its end, and
        /// from behind the player only where there is room to pass. topSpeed is the stretch's, m/s.
        /// </summary>
        public static bool TryPlace(double z, bool behind, out float stopZ, out float topSpeed)
        {
            stopZ = StopZ;
            topSpeed = NpcSteering.MaxSpeed;
            if (z < CourseMap.HighCountryZ) return IsValidSpawnZ((float)z, behind);
            if (!NpcZones.TryGetZone(z, out NpcZone zone) || (behind && !zone.Overtaking)) return false;

            stopZ = zone.StopZ;
            topSpeed = zone.TopSpeed;
            return z >= zone.Start + ZoneRoom && z <= stopZ - AheadRoom;
        }

        /// <summary>The first metres of a zone are left alone: its signs stand there.</summary>
        public const float ZoneRoom = 20f;

        /// <summary>
        /// What a rider's speed is multiplied by for being ahead metres in front of the player: 1 up to
        /// WaitFrom, then easing to 1 - WaitMost at WaitFull and beyond.
        /// </summary>
        public static float WaitFactor(float ahead)
        {
            if (!(ahead > WaitFrom)) return 1f;
            return 1f - WaitMost * Math.Min(1f, (ahead - WaitFrom) / (WaitFull - WaitFrom));
        }

        /// <summary>
        /// A quiet moment to build the riders' bodies ahead of time: not riding (the title, a
        /// pause, the results) or riding where no rider joins (the first StartZ metres).
        /// </summary>
        public static bool CanWarmUp(bool riding, float playerZ)
        {
            return !riding || DesiredOnCourse(playerZ) == 0;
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
