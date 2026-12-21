using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Who may take the HUD's announcement slot (AnnounceRules): the last line wins it, except
    /// that an animal's or the course's line never covers the Sasquatch's while that is up, and
    /// any line takes an empty slot.
    /// </summary>
    [TestFixture]
    public class AnnounceRulesTests
    {
        private static readonly AnnounceSource[] Sources =
        {
            AnnounceSource.General, AnnounceSource.Sasquatch, AnnounceSource.Wildlife, AnnounceSource.Course
        };

        [Test]
        public void Sources_AreTheFour_TheCourseLast()
        {
            Assert.AreEqual(Sources.Length, Enum.GetValues(typeof(AnnounceSource)).Length);
            Assert.AreEqual(3, (int)AnnounceSource.Course, "the list is append only");
        }

        [Test]
        public void OnlyTheSasquatchsLine_HoldsOffTheAnimalsAndTheCourse()
        {
            int blocked = 0;
            foreach (AnnounceSource current in Sources)
            {
                foreach (AnnounceSource incoming in Sources)
                {
                    bool held = current == AnnounceSource.Sasquatch
                        && (incoming == AnnounceSource.Wildlife || incoming == AnnounceSource.Course);
                    Assert.AreEqual(!held, AnnounceRules.MayReplace(true, current, incoming), $"{incoming} over {current}");
                    Assert.IsTrue(AnnounceRules.MayReplace(false, current, incoming), $"{incoming} over nothing ({current} last)");
                    if (held) blocked++;
                }
            }
            Assert.AreEqual(2, blocked);
        }
    }
}
