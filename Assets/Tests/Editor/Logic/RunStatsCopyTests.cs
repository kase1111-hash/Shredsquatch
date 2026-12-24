using System;
using System.Reflection;
using NUnit.Framework;
using Shredsquatch.Core;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A run's stats, taken down and put back: everything in them, whatever is added later.</summary>
    [TestFixture]
    public class RunStatsCopyTests
    {
        private static readonly FieldInfo[] Fields = typeof(RunStats).GetFields(BindingFlags.Public | BindingFlags.Instance);

        /// <summary>Stats with something else in every field, and points from every source.</summary>
        internal static RunStats Full()
        {
            var run = new RunStats();
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                run.AddPoints(source, 100 + (int)source);
                if ((int)source % 3 == 0) run.AddPoints(source, 7);
            }
            int next = 3;
            foreach (FieldInfo field in Fields)
            {
                if (field.FieldType == typeof(int)) field.SetValue(run, next);
                else if (field.FieldType == typeof(float)) field.SetValue(run, next + 0.37f);
                else if (field.FieldType == typeof(double)) field.SetValue(run, next + 0.123456789);
                else if (field.FieldType == typeof(bool)) field.SetValue(run, true);
                else Assert.Fail(field.Name + " is a " + field.FieldType.Name + ": CopyFrom and this test have to learn it");
                next += 11;
            }
            return run;
        }

        internal static void AssertSame(RunStats expected, RunStats actual, string what)
        {
            foreach (FieldInfo field in Fields) Assert.AreEqual(field.GetValue(expected), field.GetValue(actual), what + ": " + field.Name);
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                Assert.AreEqual(expected.PointsFrom(source), actual.PointsFrom(source), what + ": points from " + source);
                Assert.AreEqual(expected.TimesFrom(source), actual.TimesFrom(source), what + ": times from " + source);
            }
        }

        [Test]
        public void ACopy_HasEverything_AndIsItsOwn()
        {
            RunStats run = Full();
            var copy = new RunStats();
            copy.AddPoints(ScoreSource.Coin, 5);
            copy.CopyFrom(run);
            AssertSame(run, copy, "copied");

            int coins = run.PointsFrom(ScoreSource.Coin), score = run.TrickScore;
            copy.AddPoints(ScoreSource.Coin, 50);
            Assert.AreEqual(coins, run.PointsFrom(ScoreSource.Coin), "the copy's points are not the run's");
            Assert.AreEqual(score, run.TrickScore);

            copy.CopyFrom(new RunStats());
            AssertSame(new RunStats(), copy, "a copy of nothing");
            copy.CopyFrom(null);
            AssertSame(new RunStats(), copy, "no run at all changes nothing");
        }

        [Test]
        public void TheSources_GoAndComeBack_WhateverTheScore()
        {
            RunStats run = Full();
            run.CopySources(out int[] points, out int[] times);
            var back = new RunStats { TrickScore = 77 };
            back.SetSources(points, times);
            foreach (ScoreSource source in Enum.GetValues(typeof(ScoreSource)))
            {
                Assert.AreEqual(run.PointsFrom(source), back.PointsFrom(source));
                Assert.AreEqual(run.TimesFrom(source), back.TimesFrom(source));
            }
            Assert.AreEqual(77, back.TrickScore, "the score is a field of its own");

            points[0]++;
            Assert.AreNotEqual(points[0], run.PointsFrom(ScoreSource.Other), "the arrays are nobody else's");
        }

        [Test]
        public void ArraysOfAnotherVersion_DoWhatTheyCan()
        {
            RunStats run = Full();
            run.SetSources(new[] { 1, 2, 3 }, new int[200]);
            Assert.AreEqual(1, run.PointsFrom(ScoreSource.Other));
            Assert.AreEqual(3, run.PointsFrom(ScoreSource.Grind));
            Assert.AreEqual(0, run.PointsFrom(ScoreSource.Coin), "a source from after it has paid nothing");
            Assert.AreEqual(0, run.TimesFrom(ScoreSource.Other));

            run.SetSources(null, null);
            Assert.AreEqual(0, run.PointsFrom(ScoreSource.Other));
        }
    }
}
