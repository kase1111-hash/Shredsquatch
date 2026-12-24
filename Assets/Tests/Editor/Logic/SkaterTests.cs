using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ice skaters: where they go round (inside their own place, apart, off the safe way), when running into one
    /// is a wipeout and when a bump, how they fall and get up again, and how the others wait for them.
    /// </summary>
    [TestFixture]
    public class SkaterTests
    {
        private const float Dt = 1f / 60f;

        private static IEnumerable<(int Seed, LakeArea Area, bool Two)> Areas()
        {
            for (int i = 0; i < 40; i++)
            {
                int seed = i * 7919 - 1234;
                for (int cycle = 0; cycle < 3; cycle++)
                {
                    for (int lane = -1; lane <= 1; lane++)
                    {
                        Assert.IsTrue(LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Skating, 0, out LakeArea first), "every lake has skating");
                        bool two = LakeLayout.TryArea(seed, cycle, lane, LakeAreaKind.Skating, 1, out LakeArea second);
                        yield return (seed, first, two);
                        if (two) yield return (seed, second, true);
                    }
                }
            }
        }

        // ---- Where they go -------------------------------------------------------------------------

        [Test]
        public void EveryWay_IsClosed_EvenlyPaced_AndPointsWhereItGoes()
        {
            foreach (SkaterGroupKind kind in (SkaterGroupKind[])Enum.GetValues(typeof(SkaterGroupKind)))
            {
                SkatePath path = SkatersLayout.PathOf(kind);
                Assert.That(path.Length, Is.InRange(25f, 110f), kind.ToString());
                path.At(0f, out float x0, out float z0, out _, out _);
                path.At(path.Length, out float x1, out float z1, out _, out _);
                Assert.AreEqual(x0, x1, 0.02f);
                Assert.AreEqual(z0, z1, 0.02f);
                const float step = 0.1f;
                for (float s = 0f; s < path.Length; s += step)
                {
                    path.At(s, out float ax, out float az, out float yaw, out _);
                    path.At(s + step, out float bx, out float bz, out _, out _);
                    float dx = bx - ax, dz = bz - az, moved = MathF.Sqrt(dx * dx + dz * dz);
                    Assert.AreEqual(step, moved, 0.012f, kind + " at " + s);
                    Assert.Greater((dx * MathF.Sin(yaw) + dz * MathF.Cos(yaw)) / moved, 0.98f, kind + " looks where it goes at " + s);
                    Assert.LessOrEqual(Math.Abs(ax), path.HalfWidth + 0.05f);
                    Assert.LessOrEqual(Math.Abs(az), path.HalfLength + 0.05f);
                }
            }
        }

        [Test]
        public void TheGroups_StayInTheirPlace_Apart_AndOffTheSafeWay()
        {
            var plans = new List<SkaterGroupPlan>();
            var mirrored = new HashSet<bool>();
            foreach ((int seed, LakeArea area, bool two) in Areas())
            {
                foreach (bool light in new[] { false, true })
                {
                    SkatersLayout.Plan(seed, area, two, light, plans);
                    Assert.Greater(plans.Count, 0);
                    for (int i = 0; i < plans.Count; i++)
                    {
                        SkaterGroupPlan p = plans[i];
                        mirrored.Add(p.Mirrored);
                        SkatePath path = SkatersLayout.PathOf(p.Kind);
                        float reach = p.Kind == SkaterGroupKind.Family ? SkaterGroup.HandGap : 0f;
                        double x = area.CentreX + p.X, z = area.StartZ + p.Z;
                        Assert.LessOrEqual(Math.Abs(p.X) + path.HalfWidth + reach, area.HalfWidth, p.Kind + " across");
                        Assert.GreaterOrEqual(z - path.HalfLength, area.StartZ, p.Kind + " above");
                        Assert.LessOrEqual(z + path.HalfLength, area.EndZ, p.Kind + " below");
                        for (int j = 0; j < i; j++)
                        {
                            SkaterGroupPlan q = plans[j];
                            SkatePath other = SkatersLayout.PathOf(q.Kind);
                            bool apart = Math.Abs(p.X - q.X) >= path.HalfWidth + other.HalfWidth + SkatersLayout.Room
                                || Math.Abs(p.Z - q.Z) >= path.HalfLength + other.HalfLength + SkatersLayout.Room;
                            Assert.IsTrue(apart, p.Kind + " and " + q.Kind);
                        }
                        for (double v = z - path.HalfLength; v <= z + path.HalfLength; v += 4)
                        {
                            Assert.Greater(Math.Abs(LakeLayout.SafeX(seed, x, v) - x), path.HalfWidth + 2.0, "on the safe way");
                        }
                    }
                }
            }
            Assert.AreEqual(2, mirrored.Count, "both ways round");
        }

        [Test]
        public void ALake_HasTenOut_AndAPhoneSix_WhetherInOnePlaceOrTwo()
        {
            var plans = new List<SkaterGroupPlan>();
            var kinds = new HashSet<SkaterGroupKind>();
            foreach ((int seed, LakeArea area, bool two) in Areas())
            {
                if (area.Index != 0) continue;
                foreach (bool light in new[] { false, true })
                {
                    int people = 0;
                    kinds.Clear();
                    for (int index = 0; index < (two ? 2 : 1); index++)
                    {
                        Assert.IsTrue(LakeLayout.TryArea(seed, area.Cycle, area.Lane, LakeAreaKind.Skating, index, out LakeArea a));
                        SkatersLayout.Plan(seed, a, two, light, plans);
                        foreach (SkaterGroupPlan p in plans)
                        {
                            people += p.People;
                            Assert.IsTrue(kinds.Add(p.Kind), "one of each");
                        }
                    }
                    Assert.AreEqual(light ? SkatersLayout.LightPeople : SkatersLayout.People, people);
                    Assert.LessOrEqual(people, light ? LakeLifeRules.LightPool : LakeLifeRules.Pool);
                }
            }
        }

        // ---- Into somebody -------------------------------------------------------------------------

        [Test]
        public void HowFastIsTooFast_EasesWithTheDifficulty_AndForARiderWithASled()
        {
            Assert.AreEqual(45f, SkaterRules.WipeoutKmh(Difficulty.Easy, false));
            Assert.AreEqual(35f, SkaterRules.WipeoutKmh(Difficulty.Normal, false));
            Assert.AreEqual(28f, SkaterRules.WipeoutKmh(Difficulty.Hard, false));
            Assert.AreEqual(22f, SkaterRules.WipeoutKmh(Difficulty.Extreme, false));
            foreach (Difficulty d in Difficulties.Order) Assert.AreEqual(45f, SkaterRules.WipeoutKmh(d, true));

            Assert.AreEqual(SkateHit.Bump, SkaterRules.Judge(34.9f, 35f, false, false));
            Assert.AreEqual(SkateHit.Wipeout, SkaterRules.Judge(35f, 35f, false, false));
            Assert.AreEqual(SkateHit.Bump, SkaterRules.Judge(90f, 35f, true, false), "only just up again: once is enough");
            Assert.AreEqual(SkateHit.Bump, SkaterRules.Judge(90f, 35f, false, true), "they are down already");
        }

        [Test]
        public void ATouch_IsFoundAtAnySpeedAndFrameRate_ByHowFastTheTwoClosed()
        {
            foreach (float fps in new[] { 20f, 60f, 144f })
            foreach (float speed in new[] { 3f, 12f, 40f })
            foreach (float aside in new[] { 0f, 0.4f, 0.8f, 0.95f, 2f })
            {
                float dt = 1f / fps, step = speed * dt, z = -6f;
                bool touched = false;
                float closing = 0f;
                for (; z < 6f && !touched; z += step) touched = SkaterRules.Touched(aside, 0f, z, aside, 0f, z + step, dt, out closing);
                string what = $"{speed} m/s {aside} m aside at {fps}";
                Assert.AreEqual(aside < SkaterRules.TouchRadius, touched, what);
                if (!touched) continue;
                // Into them squarely is the whole of the speed, along their sleeve hardly any
                float share = MathF.Sqrt(1f - aside * aside / (SkaterRules.TouchRadius * SkaterRules.TouchRadius));
                Assert.AreEqual(speed * share, closing, speed * 0.03f + 0.01f, what);
            }

            Assert.IsFalse(SkaterRules.Touched(0f, 1.9f, -1f, 0f, 1.9f, 1f, Dt, out _), "over their head");
            Assert.IsFalse(SkaterRules.Touched(0f, 0f, 1f, 0f, 0f, 3f, Dt, out _), "going away");
            Assert.IsFalse(SkaterRules.Touched(0f, 0f, -60f, 0f, 0f, 10f, Dt, out _), "put somewhere else is not ridden there");
            Assert.IsTrue(SkaterRules.Touched(0.1f, 0f, 0.1f, 0.1f, 0f, 0.1f, Dt, out float none), "standing on them");
            Assert.AreEqual(0f, none);
        }

        // ---- Down and up again ----------------------------------------------------------------------

        [Test]
        public void KnockedOver_TheySlideALittle_Sit_AndAreUpWithinFourSeconds()
        {
            foreach (float speed in new[] { 0f, 4f, 30f })
            {
                var body = new SkateBody();
                body.Place(0f, 0f, 1f);
                body.Knock(0f, speed);
                Assert.IsTrue(body.IsDown);
                float seconds = 0f, deepest = 0f;
                int ups = 0;
                while (body.StepFall(Dt) && seconds < 10f)
                {
                    seconds += Dt;
                    deepest = Math.Max(deepest, body.Down);
                    if (body.JustUp) ups++;
                }
                if (body.JustUp) ups++;
                Assert.That(seconds, Is.InRange(2.5f, 4.6f), "from " + speed);
                Assert.AreEqual(1f, deepest, 0.01f, "sat right down");
                Assert.AreEqual(0f, body.Down, 0.01f);
                Assert.AreEqual(1, ups, "up once");
                Assert.IsTrue(body.InControl);
                Assert.That(MathF.Sqrt(body.X * body.X + body.Z * body.Z), Is.InRange(0.3f, 6f), "not across the lake");
            }
        }

        [Test]
        public void Bumped_TheyWobble_AndGoOn()
        {
            var body = new SkateBody();
            body.Place(0f, 0f, 0f);
            body.Bump(1f, 0f);
            Assert.IsFalse(body.IsDown);
            float seconds = 0f, wobble = 0f;
            while (body.StepFall(Dt) && seconds < 10f)
            {
                seconds += Dt;
                wobble = Math.Max(wobble, body.Wobble);
                Assert.AreEqual(0f, body.Down);
            }
            Assert.AreEqual(SkateBody.BumpSeconds, seconds, 0.1f);
            Assert.Greater(wobble, 0.5f);
            Assert.That(body.X, Is.InRange(0.2f, 2.5f), "nudged the way they were pushed");

            body.Knock(0f, 5f);
            body.Bump(1f, 0f);
            Assert.IsTrue(body.IsDown, "no nudging one who is down");
        }

        private static SkaterGroupPlan Plan(SkaterGroupKind kind, float start = 0.1f)
        {
            return new SkaterGroupPlan { Kind = kind, X = 0f, Z = 40f, People = kind == SkaterGroupKind.Lesson ? 5 : kind == SkaterGroupKind.Family ? 3 : 1, Start = start };
        }

        [Test]
        public void EveryGroup_GoesRound_Smoothly_InItsOrder()
        {
            var nobody = new SkateWorld();
            foreach (SkaterGroupKind kind in (SkaterGroupKind[])Enum.GetValues(typeof(SkaterGroupKind)))
            {
                var group = new SkaterGroup(Plan(kind));
                float gone = 0f;
                for (int i = 0; i < 60 * 60; i++)
                {
                    float x = group.Skaters[0].Body.X, z = group.Skaters[0].Body.Z;
                    group.Step(Dt, nobody);
                    foreach (Skater s in group.Skaters)
                    {
                        Assert.Less(s.Body.Speed, 6.5f, kind + ": nobody jumps");
                        Assert.IsTrue(s.Body.InControl);
                    }
                    float dx = group.Skaters[0].Body.X - x, dz = group.Skaters[0].Body.Z - z;
                    gone += MathF.Sqrt(dx * dx + dz * dz);
                    for (int n = 1; n < group.Skaters.Length; n++)
                    {
                        SkateBody a = group.Skaters[n - 1].Body, b = group.Skaters[n].Body;
                        float gap = MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
                        Assert.That(gap, Is.InRange(0.75f, 2.1f), kind + " " + n);
                    }
                }
                Assert.Greater(gone, 40f, kind + " gets about");
            }
        }

        [Test]
        public void WhenOneFalls_TheOthersWait_AndThenAllGoOn()
        {
            var nobody = new SkateWorld();
            var group = new SkaterGroup(Plan(SkaterGroupKind.Lesson));
            for (int i = 0; i < 120; i++) group.Step(Dt, nobody);
            group.Skaters[2].Body.Knock(3f, 5f);
            float waited = 0f, pace = 0f;
            for (int i = 0; i < 60 * 12; i++)
            {
                group.Step(Dt, nobody);
                if (group.Waiting)
                {
                    waited += Dt;
                    if (waited > 1.5f && group.Skaters[2].Body.IsDown) Assert.Less(group.Skaters[0].Body.Speed, 0.5f, "the teacher stands");
                }
                pace = group.Skaters[0].Body.Speed;
            }
            Assert.That(waited, Is.InRange(3f, 8f));
            Assert.IsFalse(group.Waiting);
            Assert.Greater(pace, 1.5f, "off again");
            SkateBody ahead = group.Skaters[1].Body, fell = group.Skaters[2].Body;
            Assert.Less(MathF.Sqrt((ahead.X - fell.X) * (ahead.X - fell.X) + (ahead.Z - fell.Z) * (ahead.Z - fell.Z)), 2.2f, "back in the row");
        }

        [Test]
        public void ASkaterInTheWay_SwervesOnEasy_ALittleOnNormal_AndNotOnHard()
        {
            float Miss(Difficulty difficulty, bool towing, SkaterGroupKind kind)
            {
                var group = new SkaterGroup(Plan(kind));
                Skater s = group.Skaters[0];
                float most = 0f;
                var still = new SkaterGroup(Plan(kind));
                for (int i = 0; i < 90; i++)
                {
                    // Straight at where they stand, from 20 m up the hill
                    var world = new SkateWorld { Riding = true, Difficulty = difficulty, Towing = towing, RiderX = s.Body.X + 0.1f, RiderZ = s.Body.Z - 20f + i * 0.2f, RiderVZ = 15f };
                    group.Step(Dt, world);
                    still.Step(Dt, new SkateWorld());
                    float dx = s.Body.X - still.Skaters[0].Body.X, dz = s.Body.Z - still.Skaters[0].Body.Z;
                    most = Math.Max(most, MathF.Sqrt(dx * dx + dz * dz));
                }
                return most;
            }

            Assert.AreEqual(SkaterGroup.DodgeEasy, Miss(Difficulty.Easy, false, SkaterGroupKind.Star), 0.25f);
            Assert.AreEqual(SkaterGroup.DodgeEasy, Miss(Difficulty.Hard, true, SkaterGroupKind.Star), 0.25f, "a sled comes first");
            Assert.AreEqual(SkaterGroup.DodgeNormal, Miss(Difficulty.Normal, false, SkaterGroupKind.Family), 0.15f);
            Assert.Less(Miss(Difficulty.Normal, false, SkaterGroupKind.Star), 0.05f, "in the middle of a figure");
            Assert.Less(Miss(Difficulty.Normal, false, SkaterGroupKind.Learner), 0.05f, "too small to look round");
            foreach (SkaterGroupKind kind in new[] { SkaterGroupKind.Star, SkaterGroupKind.Family })
            {
                Assert.Less(Miss(Difficulty.Hard, false, kind), 0.05f, "on Hard nobody gets out of the way");
                Assert.Less(Miss(Difficulty.Extreme, false, kind), 0.05f, "nor past it");
            }
            Assert.Greater(SkaterGroup.DodgeEasy, SkaterRules.TouchRadius * 2f, "on Easy, right out of the way");
        }

        // ---- Which set is out ---------------------------------------------------------------------

        [Test]
        public void OneSetAtATime_OutLongBeforeTheRiderGetsThere_AndTillTheyAreWellPast()
        {
            foreach ((int seed, LakeArea area, bool two) in Areas())
            {
                if (area.Index != 0) continue;
                Assert.IsTrue(LakeLayout.TryArea(seed, area.Cycle, area.Lane, LakeAreaKind.Hockey, 0, out LakeArea hockey), "every lake has a rink");
                if (two)
                {
                    Assert.IsTrue(LakeLayout.TryArea(seed, area.Cycle, area.Lane, LakeAreaKind.Skating, 1, out LakeArea second));
                    Assert.AreEqual(area.StartZ, second.StartZ, "both places are one set");
                    Assert.AreEqual(area.EndZ, second.EndZ);
                }
                double lake = CourseMap.SectionStart(CourseSection.Lake, area.Cycle);
                LakeSet At(double z) => LakeLifeRules.SetAt(z, area.StartZ, area.EndZ, hockey.StartZ, hockey.EndZ);
                Assert.GreaterOrEqual(area.StartZ - LakeLifeRules.Ahead, lake, "it is asked for on the lake only");
                for (double z = area.StartZ - 150; z <= area.EndZ + 25; z += 5) Assert.AreEqual(LakeSet.Skaters, At(z), "v " + (z - lake));
                for (double z = hockey.StartZ - 150; z <= hockey.EndZ + 25; z += 5) Assert.AreEqual(LakeSet.Hockey, At(z), "v " + (z - lake));
                Assert.AreEqual(LakeSet.None, At(lake - 10));
                Assert.AreEqual(LakeSet.None, At(hockey.EndZ + 60));
                Assert.Greater(LakeLifeRules.Ahead, LakeLifeRules.CallAhead);
            }
        }

        [Test]
        public void TheRink_LiesOnItsOwnPlace_AndItsScoreboardBesideIt()
        {
            foreach ((int seed, LakeArea area, bool _) in Areas())
            {
                Assert.IsTrue(LakeLayout.TryArea(seed, area.Cycle, area.Lane, LakeAreaKind.Hockey, 0, out LakeArea hockey));
                Assert.AreEqual(HockeyRules.HalfWidth, hockey.HalfWidth, 1e-6);
                Assert.AreEqual(HockeyRules.HalfLength * 2f, hockey.EndZ - hockey.StartZ, 1e-6);

                // Its scoreboard stands clear of the safe way, of the thin ice and of the shacks
                double x = hockey.CentreX - hockey.Side * (HockeyRules.HalfWidth + HockeyRules.BoardOut), z = (hockey.StartZ + hockey.EndZ) * 0.5 + HockeyRules.BoardAlong;
                Assert.Greater(Math.Abs(LakeLayout.SafeX(seed, x, z) - x), 12.0);
                var patches = new List<LakePatch>();
                LakeLayout.PatchesInRect(seed, x - 6, z - 6, x + 6, z + 6, patches);
                Assert.AreEqual(0, patches.Count);
                var shacks = new List<LakeShack>();
                LakeLayout.ShacksInRect(seed, x - 8, z - 8, x + 8, z + 8, shacks);
                Assert.AreEqual(0, shacks.Count);
            }
            Assert.AreEqual(0.04, CourseMap.LakeGrade);
        }
    }
}
