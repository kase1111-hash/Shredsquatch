using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Lake
{
    /// <summary>Who goes round together.</summary>
    public enum SkaterGroupKind
    {
        /// <summary>A teacher with children in a row behind, on a winding way.</summary>
        Lesson,
        /// <summary>Somebody who can really skate: figure eights, and a spin where they cross.</summary>
        Star,
        /// <summary>Two grown-ups with a child between them, hand in hand, round an oval.</summary>
        Family,
        /// <summary>Somebody small learning, holding on to a penguin on runners.</summary>
        Learner
    }

    /// <summary>One group's place on a skating area: metres from the area's middle across and from its top edge down.</summary>
    public struct SkaterGroupPlan
    {
        public SkaterGroupKind Kind;
        public float X, Z;

        /// <summary>Their way is laid out the other way round.</summary>
        public bool Mirrored;

        /// <summary>How far round they are to begin with, 0..1.</summary>
        public float Start;

        public int People;

        /// <summary>Picks their clothes.</summary>
        public int LookSeed;
    }

    /// <summary>
    /// Who skates on a lake's skating areas (LakeLayout), and where: every group has a part of the ice to itself.
    /// The same for the same seed. A lake with two areas has the lesson and the star on the first, the family
    /// and the learner on the second; with one, all four are on it.
    /// </summary>
    public static class SkatersLayout
    {
        public const int SaltSkaters = 430;

        /// <summary>How many are out at once, and with the light tree line (a phone, Low quality).</summary>
        public const int People = 10, LightPeople = 6;

        /// <summary>The ways they go round, half across and half along (m); the star's is two rings of StarRadius.</summary>
        public const float LessonAcross = 8f, LessonAlong = 17f, StarRadius = 5.5f, FamilyAcross = 7.5f, FamilyAlong = 15f, LearnerAcross = 4.5f, LearnerAlong = 6f;

        /// <summary>Nobody's way comes nearer to the edge of the area or to the next group's than this (m): room to swerve in.</summary>
        public const float Room = 2f;

        /// <summary>The groups of one area, into plans (cleared first).</summary>
        public static void Plan(int seed, in LakeArea area, bool twoAreas, bool light, List<SkaterGroupPlan> plans)
        {
            plans.Clear();
            int lake = area.Cycle * 64 + area.Lane;
            float length = (float)(area.EndZ - area.StartZ);
            int side = Roll(seed, lake, area.Index * 16) < 0.5f ? 1 : -1;
            bool all = !twoAreas, first = all || area.Index == 0, second = all || area.Index == 1;
            float upper = all ? length * 0.25f : length * 0.42f, lower = all ? length * 0.72f : length * 0.42f;

            if (first)
            {
                Add(SkaterGroupKind.Lesson, -11.5f * side, upper, light ? 3 : 5);
                Add(SkaterGroupKind.Star, 11.5f * side, upper + 1f, 1);
            }
            if (second)
            {
                Add(SkaterGroupKind.Family, 11f * side, lower, light ? 2 : 3);
                if (!light) Add(SkaterGroupKind.Learner, -11f * side, lower, 1);
            }

            void Add(SkaterGroupKind kind, float x, float z, int people)
            {
                int key = (int)kind * 4 + 1;
                plans.Add(new SkaterGroupPlan
                {
                    Kind = kind, X = x, Z = z, People = people,
                    Mirrored = Roll(seed, lake, key) < 0.5f,
                    Start = Roll(seed, lake, key + 1),
                    LookSeed = (int)(Roll(seed, lake, key + 2) * 1024f)
                });
            }
        }

        /// <summary>The way a group goes round, about its own middle.</summary>
        public static SkatePath PathOf(SkaterGroupKind kind)
        {
            switch (kind)
            {
                case SkaterGroupKind.Star: return SkatePath.Eight(StarRadius);
                case SkaterGroupKind.Family: return SkatePath.Oval(FamilyAcross, FamilyAlong);
                case SkaterGroupKind.Learner: return SkatePath.Oval(LearnerAcross, LearnerAlong);
                default: return SkatePath.Snake(LessonAcross, LessonAlong, 0.1f);
            }
        }

        private static float Roll(int seed, int lake, int what)
        {
            return (float)TerrainFeatures.U01(seed, lake, what, SaltSkaters);
        }
    }
}
