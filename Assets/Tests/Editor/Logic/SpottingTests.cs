using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>Seeing the animals: what counts as seen, what it is called, and that each kind is told once, one at a time.</summary>
    [TestFixture]
    public class SpottingTests
    {
        private static AnimalKind[] Kinds() => (AnimalKind[])Enum.GetValues(typeof(AnimalKind));

        [Test]
        public void EveryKind_HasItsRangeItsNameAndItsKey_AndAllOfThemAreEight()
        {
            Assert.AreEqual(8, SpottingRules.KindCount);
            Assert.AreEqual(SpottingRules.KindCount, Kinds().Length);
            Assert.AreEqual(SpottingRules.KindCount, SpottingRules.Keys.Length);
            CollectionAssert.AllItemsAreUnique(SpottingRules.Keys);
            for (int i = 0; i < SpottingRules.KindCount; i++)
            {
                AnimalKind kind = Kinds()[i];
                Assert.AreEqual(i, (int)kind);
                Assert.That(SpottingRules.RangeOf(kind), Is.InRange(30f, 120f));
                Assert.AreEqual(SpottingRules.Keys[i], SpottingRules.KeyOf(kind));
                for (int count = 1; count <= SpottingRules.KindCount; count++)
                {
                    string line = SpottingRules.Line(kind, count);
                    Assert.LessOrEqual(line.Length, RideNews.LongestText, line);
                    Assert.AreEqual(line.ToUpperInvariant(), line);
                }
            }
            Assert.AreEqual("SNOW OWL SPOTTED  5 OF 8", SpottingRules.Line(AnimalKind.SnowOwl, 5));
        }

        [Test]
        public void TheKeysAreInPeoplesSaves()
        {
            CollectionAssert.AreEqual(new[]
            {
                "SeenBird", "SeenElk", "SeenFox", "SeenBear", "SeenRabbit", "SeenMoose", "SeenBrownOwl", "SeenSnowOwl"
            }, SpottingRules.Keys);
        }

        [Test]
        public void AGlimpse_IsNotEnough_AndALookIs()
        {
            var book = new SpottingBook();
            book.Open(0);
            for (int i = 0; i < 20; i++)
            {
                if (i % 3 != 2) book.Sight(AnimalKind.Fox);     // two looks, and gone again
                book.EndLook(SpottingRules.LookInterval);
            }
            Assert.AreEqual(0, book.Seen);

            book.EndLook(SpottingRules.LookInterval);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsFalse(book.Has(AnimalKind.Fox));
                book.Sight(AnimalKind.Fox);
                book.EndLook(SpottingRules.LookInterval);
            }
            Assert.IsTrue(book.Has(AnimalKind.Fox));
            Assert.IsFalse(book.Wants(AnimalKind.Fox), "nobody looks for it again");
            Assert.IsTrue(book.Wants(AnimalKind.Elk));
        }

        [Test]
        public void NewKinds_AreToldOnce_OneAtATime_WithTheirCount()
        {
            var book = new SpottingBook();
            book.Open((1 << (int)AnimalKind.Bird) | (1 << (int)AnimalKind.Elk));
            Assert.IsFalse(book.Add(AnimalKind.Bird), "that one is old");
            Assert.IsTrue(book.Add(AnimalKind.SnowOwl));
            Assert.IsTrue(book.Add(AnimalKind.Moose));
            Assert.IsFalse(book.Add(AnimalKind.Moose));

            var told = new List<string>();
            float first = -1f, second = -1f;
            for (float t = 0f; t < 10f; t += 0.02f)
            {
                if (!book.TryAnnounce(0.02f, out AnimalKind kind, out int count)) continue;
                told.Add(SpottingRules.Line(kind, count));
                if (first < 0f) first = t; else second = t;
            }
            CollectionAssert.AreEqual(new[] { "MOOSE SPOTTED  3 OF 8", "SNOW OWL SPOTTED  4 OF 8" }, told);
            Assert.GreaterOrEqual(second - first, SpottingRules.LineSeconds - 0.05f);
        }

        [Test]
        public void WithAllEight_ItIsDone_AndWhatTheSaveHoldsIsNotTold()
        {
            var book = new SpottingBook();
            book.Open(SpottingRules.All);
            Assert.IsTrue(book.IsFull);
            Assert.AreEqual(8, book.Count);
            Assert.IsFalse(book.TryAnnounce(1f, out _, out _));
            book.Open(-1);
            Assert.AreEqual(8, book.Count, "no more than there are");

            book.Open(SpottingRules.All & ~1);
            book.Add(AnimalKind.Bird);
            Assert.IsFalse(book.IsFull, "not before the last one is told");
            Assert.IsTrue(book.TryAnnounce(0.1f, out _, out int count));
            Assert.AreEqual(8, count);
            Assert.IsTrue(book.IsFull);
        }

        [TestCase(WildlifeMoment.BearTagged, false, AnimalKind.Bear)]
        [TestCase(WildlifeMoment.BearStumbled, false, AnimalKind.Bear)]
        [TestCase(WildlifeMoment.FoxBolted, true, AnimalKind.Fox)]
        [TestCase(WildlifeMoment.MooseWarned, false, AnimalKind.Moose)]
        [TestCase(WildlifeMoment.MooseCharged, false, AnimalKind.Moose)]
        [TestCase(WildlifeMoment.MooseHit, false, AnimalKind.Moose)]
        public void WhatTheRiderHadToDoWith_IsSeen(WildlifeMoment moment, bool wasHidden, AnimalKind expected)
        {
            Assert.IsTrue(SpottingRules.Met(moment, wasHidden, out AnimalKind kind));
            Assert.AreEqual(expected, kind);
        }

        [Test]
        public void WhatHappensOutOfSight_IsNot()
        {
            foreach (WildlifeMoment moment in new[] { WildlifeMoment.HerdAlerted, WildlifeMoment.FoxAlerted, WildlifeMoment.FoxHidden, WildlifeMoment.FoxBolted, WildlifeMoment.BearAppeared, WildlifeMoment.OwlHooted, WildlifeMoment.MooseLeft })
            {
                Assert.IsFalse(SpottingRules.Met(moment, false, out _), moment.ToString());
                Assert.IsFalse(SpottingRules.MetClose(moment, AnimalKind.BrownOwl, 5f, out _), moment.ToString());
            }

            Assert.IsTrue(SpottingRules.MetClose(WildlifeMoment.OwlFlew, AnimalKind.SnowOwl, 12f, out AnimalKind owl));
            Assert.AreEqual(AnimalKind.SnowOwl, owl);
            Assert.IsFalse(SpottingRules.MetClose(WildlifeMoment.OwlFlew, AnimalKind.SnowOwl, 60f, out _), "the Sasquatch sent it off, far away");
            Assert.IsTrue(SpottingRules.MetClose(WildlifeMoment.FlockFlushed, AnimalKind.Bird, 10f, out _));
            Assert.IsTrue(SpottingRules.MetClose(WildlifeMoment.HerdScattered, AnimalKind.Bird, 10f, out AnimalKind herd));
            Assert.AreEqual(AnimalKind.Elk, herd);
        }
    }
}
