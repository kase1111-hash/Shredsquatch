using NUnit.Framework;
using Shredsquatch.Npc;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words the business mogul brings to the HUD and the results: the mug's announcement
    /// and its popup label, and the results' line for the moguls a run mugged, with the room
    /// the results' news makes for it.
    /// </summary>
    [TestFixture]
    public class UiMogulWordingTests
    {
        // The announcement box: 880 px of 72 px bold capitals; its subtitle 920 px of 30 px
        private const float AnnounceWidth = 880f;
        private const int AnnounceFont = 72;
        private const float SubtitleWidth = 920f;
        private const int SubtitleFont = 30;

        // The longest results line today, which PhoneLayoutTests fits on one line of the panel
        private const string LongestResultsLine = "Achievement: Get Me Off This Mountain!";

        [Test]
        public void TheMugAnnouncement_SaysWhatHappened_AndFitsItsBoxes()
        {
            Assert.AreEqual("MUGGED!", MogulText.MuggedTitle);
            Assert.AreEqual("MUGGED!", MogulText.MuggedLabel);
            Assert.AreEqual("+1,000 and his gold skis!", MogulText.MuggedSubtitle(MogulRules.MugPoints, true));
            Assert.AreEqual("+1,000", MogulText.MuggedSubtitle(MogulRules.MugPoints, false), "the skis are won once a run");
            Assert.AreEqual("His gold skis are yours!", MogulText.MuggedSubtitle(0, true));
            Assert.IsNull(MogulText.MuggedSubtitle(0, false), "a mug that paid nothing shows no points");

            Assert.LessOrEqual(BoldWidth(MogulText.MuggedTitle, AnnounceFont), AnnounceWidth);
            Assert.LessOrEqual(BoldWidth(MogulText.MuggedSubtitle(MogulRules.MugPoints, true), SubtitleFont), SubtitleWidth);

            // Long enough to read, short enough not to hold the slot from what comes next
            Assert.That(MogulText.MuggedSeconds, Is.InRange(2f, 4f));
        }

        [Test]
        public void Results_NameTheMugs_AndMakeRoomForThem()
        {
            Assert.IsNull(MogulText.Mugged(0));
            Assert.IsNull(MogulText.Mugged(-1));
            Assert.AreEqual("Mugged the business mogul!", MogulText.Mugged(1));
            Assert.AreEqual("Mugged the business mogul twice!", MogulText.Mugged(2));
            Assert.AreEqual("Mugged the business mogul 3 times!", MogulText.Mugged(3));
            Assert.LessOrEqual(MogulText.Mugged(99).Length, LongestResultsLine.Length);

            // The panel's line count never grows: an achievement line gives way to each news line
            Assert.AreEqual(ResultsNews.AchievementLines, ResultsNews.ShownAchievements(0));
            Assert.AreEqual(4, ResultsNews.ShownAchievements(0));
            Assert.AreEqual(3, ResultsNews.ShownAchievements(1), "a bear line or a mug line");
            Assert.AreEqual(2, ResultsNews.ShownAchievements(2), "both");
            Assert.AreEqual(2, ResultsNews.ShownAchievements(5), "never fewer than two");
            Assert.AreEqual(4, ResultsNews.ShownAchievements(-1));
        }

        // A bold capital is about 0.62 of its font size wide (as UiWildlifeWordingTests)
        private static float BoldWidth(string text, int fontSize)
        {
            return text.Length * fontSize * 0.62f;
        }
    }
}
