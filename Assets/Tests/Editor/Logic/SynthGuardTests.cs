using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Audio;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>One sound that cannot be made does not take the others along (SynthGuard).</summary>
    [TestFixture]
    public class SynthGuardTests
    {
        [Test]
        public void WhatFails_IsToldOnce_TriedAgainOnce_AndLetBe()
        {
            var said = new List<string>();
            var guard = new SynthGuard(3, said.Add);
            int tries = 0;
            Func<bool> broken = () => { tries++; throw new OutOfMemoryException("no room"); };

            for (int i = 0; i < 100; i++)
            {
                Assert.IsFalse(guard.Run(1, "Evening", broken, out bool finished));
                Assert.IsFalse(finished);
            }
            Assert.AreEqual(SynthGuard.MostTries, tries);
            Assert.IsFalse(guard.Allows(1));
            Assert.AreEqual(1, said.Count, "one line in the log");
            StringAssert.Contains("Evening", said[0]);
            StringAssert.Contains("no room", said[0]);

            Assert.IsTrue(guard.Run(2, "Night", () => true, out bool night), "the next is made all the same");
            Assert.IsTrue(night);
        }

        [Test]
        public void AFailureThatPasses_IsMadeUpFor()
        {
            var guard = new SynthGuard(1, null);
            bool room = false;
            Func<bool> work = () => room ? true : throw new InvalidOperationException();
            Assert.IsFalse(guard.Run(0, "Night", work, out _));
            room = true;
            Assert.IsTrue(guard.Run(0, "Night", work, out bool finished));
            Assert.IsTrue(finished);
        }

        [Test]
        public void WorkInPieces_GoesOnUntilItIsFinished()
        {
            var guard = new SynthGuard(1, null);
            int steps = 0;
            bool finished = false;
            while (!finished) Assert.IsTrue(guard.Run(0, "Night", () => ++steps == 50, out finished));
            Assert.AreEqual(50, steps);
            Assert.IsFalse(guard.Run(1, "none such", () => true, out _));
            Assert.IsFalse(guard.Run(-1, "none such", () => true, out _));
        }
    }
}
