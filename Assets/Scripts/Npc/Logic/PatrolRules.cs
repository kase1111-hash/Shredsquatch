using System;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The ski patrol, with no engine. One patroller about every two kilometres from the first
    /// kilometre to the end of the course, on skis and on the snowmobile in turn, wherever riders
    /// ride (the mountain above the high country, and NpcZones); and one posted at the top of the
    /// glacier, the couloir and the cliffs, who warns whoever comes. When the Sasquatch is after
    /// the player a patroller close to it turns its head for a moment, once a chase. NpcDirector and
    /// NpcRider apply them.
    /// </summary>
    public static class PatrolRules
    {
        /// <summary>Hash salts (TerrainFeatures.U01): where each patroller is due, and how it rides.</summary>
        public const int SaltPlace = 400;
        public const int SaltRide = 401;

        // When

        /// <summary>No patroller before this, metres down the course.</summary>
        public const double StartZ = 1000;

        /// <summary>From one patroller to the next, metres of the course.</summary>
        public const double GapMin = 1600;
        public const double GapMax = 2400;

        /// <summary>Metres of slope a patroller needs before the place it pulls up.</summary>
        public const float Room = 250f;

        // Where and how it rides

        /// <summary>It starts this far to one side of the player's line, metres.</summary>
        public const float LateralMin = 5f;
        public const float LateralMax = 14f;

        /// <summary>Its speed against the player's: a patroller is there to be caught up and ridden with.</summary>
        public const float RideFactor = 0.85f;

        /// <summary>Where a patroller would pop into view it waits this long for a hidden moment, then comes as far off as it may.</summary>
        public const float VisibleGrace = 3f;

        // The posts

        /// <summary>The sections with a patroller posted at their top, in NpcLines.GetPost's order.</summary>
        private static readonly CourseSection[] PostSections = { CourseSection.Glacier, CourseSection.Couloir, CourseSection.Cliffs };

        /// <summary>A post is this far above its section's first metre, and this far to one side of the player's line, metres.</summary>
        public const double PostAbove = 30;
        public const float PostAside = 9f;

        /// <summary>A post is manned once the player is this near it, and no more once this near: nobody appears out of thin air.</summary>
        public const float PostFar = 340f;
        public const float PostNear = 170f;

        /// <summary>Beyond this a new post is too small on the slope to be seen coming; nearer, it has to be out of sight.</summary>
        public const float PostUnseen = 220f;

        /// <summary>Posted, a patroller waves at a player this near, and calls out the warning from this near, metres.</summary>
        public const float PostWave = 90f;
        public const float PostCall = 55f;

        // The Sasquatch

        /// <summary>A patroller this near the Sasquatch (metres) can turn its head, for this long (seconds).</summary>
        public const float DistractRange = 40f;
        public const float DistractSeconds = 1.5f;

        /// <summary>How long the patroller shouts and waves its arms at it.</summary>
        public const float DistractGesture = 2.6f;

        public static int PostCount => PostSections.Length;

        public static CourseSection PostSection(int post) => PostSections[post];

        /// <summary>
        /// Where patroller number index (from 0) of a run is due, on the course: the gaps before it added up.
        /// Call with the last answer (or 0 for the first) as it goes, so a long run adds nothing up twice.
        /// </summary>
        public static double NextDue(int seed, int index, double last)
        {
            if (index <= 0) return StartZ + 200 * TerrainFeatures.U01(seed, 0, 0, SaltPlace);
            return Math.Max(last, StartZ) + GapMin + (GapMax - GapMin) * TerrainFeatures.U01(seed, index, 0, SaltPlace);
        }

        /// <summary>Which patroller number index is: skis and snowmobile in turn, the first by the seed.</summary>
        public static NpcArchetype Kind(int seed, int index)
        {
            bool first = TerrainFeatures.U01(seed, 0, 1, SaltPlace) < 0.5;
            return (index % 2 == 0) == first ? NpcArchetype.PatrolSkier : NpcArchetype.PatrolSled;
        }

        /// <summary>
        /// May a patroller be placed at course z, and where does it pull up and how fast may it go? Wherever a
        /// roaming rider may be placed ahead, with more slope before the stop.
        /// </summary>
        public static bool TryPlace(double z, out float stopZ, out float topSpeed)
        {
            return NpcSpawnRules.TryPlace(z, false, out stopZ, out topSpeed) && z >= StartZ && z <= stopZ - Room;
        }

        /// <summary>
        /// The next post down the course from a player at course z, if it is near enough to be manned: which
        /// section's (0 .. PostCount-1) and where it stands.
        /// </summary>
        public static bool TryGetPost(double playerZ, out int post, out double z)
        {
            post = -1;
            z = 0;
            if (double.IsNaN(playerZ) || playerZ + PostFar < CourseMap.HighCountryZ) return false;

            int cycle = CourseMap.CycleOf(Math.Max(playerZ + PostFar, CourseMap.HighCountryZ));
            for (int i = 0; i < PostSections.Length; i++)
            {
                double at = CourseMap.SectionStart(PostSections[i], cycle) - PostAbove;
                double ahead = at - playerZ;
                if (ahead < PostNear || ahead > PostFar) continue;
                post = i;
                z = at;
                return true;
            }
            return false;
        }

        /// <summary>The way a posted patroller faces (radians off the fall line): across the slope toward the line it stands beside (side: +1 it stands to the +X of it), half turned up the hill.</summary>
        public static float PostHeading(float side)
        {
            return side >= 0f ? -2.0f : 2.0f;
        }

        /// <summary>
        /// Does a patroller this far from the Sasquatch (metres) turn its head now? Once a chase (chase: its
        /// number, SasquatchAI.Generation; lastChase: the last one somebody did it in), and never from Hard on.
        /// </summary>
        public static bool Distracts(Difficulty difficulty, int chase, int lastChase, float distance)
        {
            return !Difficulties.IsHardOrMore(difficulty) && chase != lastChase && distance <= DistractRange;
        }
    }
}
