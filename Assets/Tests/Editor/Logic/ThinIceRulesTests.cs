using System;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// How thin ice bears a rider: a fast one for ever, a slow one for a moment, kinder on Easy and with a hurt
    /// skier aboard, with cracks well before it goes, and the same at every frame rate.
    /// </summary>
    [TestFixture]
    public class ThinIceRulesTests
    {
        private static readonly Difficulty[] All = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Extreme };

        // Seconds until it breaks at a steady speed, or -1 if it has not in a minute
        private static float Breaks(Difficulty difficulty, bool towing, float kmh, float fps)
        {
            float strain = 0f, dt = 1f / fps;
            for (int i = 1; i <= 60 * fps; i++)
            {
                strain = ThinIceRules.Step(strain, kmh, true, difficulty, towing, dt);
                if (ThinIceRules.Breaks(strain)) return i * dt;
            }
            return -1f;
        }

        [Test]
        public void AtItsSpeed_TheIceHoldsForEver_BelowIt_ItBreaksInItsTime()
        {
            foreach (Difficulty difficulty in All)
            {
                foreach (float fps in new[] { 20f, 60f, 144f })
                {
                    float holds = ThinIceRules.Holds(difficulty), seconds = ThinIceRules.SecondsToBreak(difficulty);
                    Assert.AreEqual(-1f, Breaks(difficulty, false, holds, fps), difficulty + " at " + holds);
                    Assert.AreEqual(seconds, Breaks(difficulty, false, holds - 0.1f, fps), 1.01f / fps, difficulty + " at " + fps + " fps");
                    Assert.AreEqual(seconds, Breaks(difficulty, false, 0f, fps), 1.01f / fps, "stood still, it is no worse");
                }
            }
        }

        [Test]
        public void HarderIsHarder_AndTheCracksComeBeforeTheStrain()
        {
            Assert.AreEqual((25f, 40f, 50f), (ThinIceRules.Holds(Difficulty.Easy), ThinIceRules.Holds(Difficulty.Normal), ThinIceRules.Holds(Difficulty.Hard)));
            for (int i = 1; i < All.Length; i++)
            {
                Assert.Greater(ThinIceRules.Holds(All[i]), ThinIceRules.Holds(All[i - 1]));
                Assert.Less(ThinIceRules.SecondsToBreak(All[i]), ThinIceRules.SecondsToBreak(All[i - 1]));
            }
            foreach (Difficulty difficulty in All)
            {
                Assert.GreaterOrEqual(ThinIceRules.CracksBelow(difficulty), ThinIceRules.Holds(difficulty) + 10f, "heard and seen in time to do something");
                Assert.AreEqual(0f, ThinIceRules.Step(0f, ThinIceRules.CracksBelow(difficulty) - 1f, true, difficulty, false, 1f), "and cracks alone cost nothing");
            }
        }

        [Test]
        public void WithASkierAboard_EveryDifficultyIsAsKindAsEasy()
        {
            foreach (Difficulty difficulty in All)
            {
                Assert.AreEqual(ThinIceRules.Holds(Difficulty.Easy), ThinIceRules.Holds(difficulty, true));
                Assert.AreEqual(ThinIceRules.CracksBelow(Difficulty.Easy), ThinIceRules.CracksBelow(difficulty, true));
                Assert.AreEqual(ThinIceRules.SecondsToBreak(Difficulty.Easy), Breaks(difficulty, true, 10f, 60f), 0.02f);
                Assert.AreEqual(-1f, Breaks(difficulty, true, 26f, 60f));
            }
        }

        [Test]
        public void BackAtSpeed_OrOffTheThinIce_ItEases()
        {
            foreach (Difficulty difficulty in All)
            {
                Assert.AreEqual(0.5f, ThinIceRules.Step(0.9f, 100f, true, difficulty, false, 0.4f * ThinIceRules.EaseSeconds), 1e-4f);
                Assert.AreEqual(0.5f, ThinIceRules.Step(0.9f, 0f, false, difficulty, false, 0.4f * ThinIceRules.EaseSeconds), 1e-4f, "in the air, on a rail or on thick ice");
                Assert.AreEqual(0f, ThinIceRules.Step(0.1f, 0f, false, difficulty, false, 10f));
            }
        }

        [Test]
        public void WhateverItIsGiven_StrainStaysBetweenSoundAndBroken()
        {
            foreach (float strain in new[] { float.NaN, -3f, 0f, 0.4f, 7f, float.PositiveInfinity })
            {
                foreach (float kmh in new[] { float.NaN, -10f, 0f, 200f })
                {
                    foreach (float dt in new[] { float.NaN, -1f, 0f, 0.3f, 100f })
                    {
                        Assert.That(ThinIceRules.Step(strain, kmh, true, Difficulty.Normal, false, dt), Is.InRange(0f, 1f), $"{strain} {kmh} {dt}");
                    }
                }
            }
        }

        [Test]
        public void TheCracks_ComeFasterAsItGoes_AndAreNeverABlur()
        {
            float before = float.MaxValue;
            for (float s = 0f; s <= 1f; s += 0.1f)
            {
                float gap = ThinIceRules.CrackGap(s);
                Assert.Less(gap, before);
                Assert.That(gap, Is.InRange(0.12f, 0.7f));
                before = gap;
            }
        }

        [Test]
        public void TheWarning_ComesASecondAndAHalfAhead_AlongTheWayRidden()
        {
            foreach (float kmh in new[] { 35f, 73f, 140f }) Assert.GreaterOrEqual(ThinIceRules.WarnAhead(kmh), kmh / 3.6f * 1.5f - 0.01f);
            Assert.AreEqual(ThinIceRules.NearestWarning, ThinIceRules.WarnAhead(0f));

            const int seed = 42;
            double start = CourseMap.SectionStart(CourseSection.Lake, 0);
            var patches = new System.Collections.Generic.List<LakePatch>();
            LakeLayout.PatchesInRect(seed, -200, start, 200, start + CourseMap.LakeLength, patches);
            LakePatch p = patches.Find(o => o.MaxX - o.MinX > 30);
            double x = (p.MinX + p.MaxX) * 0.5, thin = p.StartZ;
            while (!LakeLayout.ThinAt(seed, x, thin)) thin += 0.5;

            Assert.IsTrue(ThinIceRules.IsAhead(seed, x, thin - 25, 0, 9, 30));
            Assert.IsFalse(ThinIceRules.IsAhead(seed, x, thin - 25, 0, 9, 20), "not yet");
            Assert.IsFalse(ThinIceRules.IsAhead(seed, x, thin - 25, 0, -9, 60), "going the other way");
            Assert.IsTrue(ThinIceRules.IsAhead(seed, x, thin + 2, 0, 0, 0), "underfoot, stood still");
            Assert.IsFalse(ThinIceRules.IsAhead(seed, x, thin - 5, 0, 0, 30), "stood still just above it");
        }
    }
}
