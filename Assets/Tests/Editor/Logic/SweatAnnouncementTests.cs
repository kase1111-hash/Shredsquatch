using System;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ten-kilometre line is longer than any other in the HUD's announcement box: its title is
    /// written smaller where it has to be, and both lines fit in every version of the HUD.
    /// </summary>
    [TestFixture]
    public class SweatAnnouncementTests
    {
        private static readonly UiFormat[] Formats = { UiFormat.Wide, UiFormat.Tall };
        private static readonly bool[] Versions = { false, true };

        [Test]
        public void BothLines_FitTheirBoxes_InEveryVersion()
        {
            foreach (UiFormat format in Formats)
            foreach (bool phone in Versions)
            {
                string at = format + (phone ? " phone" : "");
                UiScreen hud = HudLayout.Build(format, phone);
                UiNode title = hud.Find(HudLayout.Announce);
                UiNode sub = hud.Find(HudLayout.AnnounceSub);

                int size = AnnounceRules.TitleSize(title.FontSize, title.W, ChaseText.SweatTitle.Length);
                Assert.LessOrEqual(ChaseText.SweatTitle.Length * size * AnnounceRules.CapitalEm, title.W, at);
                Assert.Greater(size, sub.FontSize, at + ": still the title");
                if (phone) Assert.GreaterOrEqual(size, 31, at + ": 10 px on the smallest phone");

                Assert.IsFalse(sub.Wrap, at);
                Assert.LessOrEqual(ChaseText.SweatSubtitle.Length * sub.FontSize * 0.5f, sub.W, at);

                // The boxes are boxes: a share of the canvas would change with the screen
                Assert.AreEqual(title.AnchorMinX, title.AnchorMaxX, at);
                Assert.AreEqual(sub.AnchorMinX, sub.AnchorMaxX, at);
            }
        }

        [Test]
        public void EveryOtherTitle_KeepsTheLayoutsSize()
        {
            foreach (UiFormat format in Formats)
            foreach (bool phone in Versions)
            {
                UiNode title = HudLayout.Build(format, phone).Find(HudLayout.Announce);
                foreach (string line in new[] { ChaseText.SpawnTitle, ChaseText.EscapedTitle, ChaseText.GaveUpTitle, "WIPEOUT!", "NEW BEST!", "" })
                {
                    Assert.AreEqual(title.FontSize, AnnounceRules.TitleSize(title.FontSize, title.W, line.Length), line);
                }
            }
        }

        [Test]
        public void TheSize_IsNeverMoreThanTheLayouts_AndNeverNothing()
        {
            Assert.AreEqual(72, AnnounceRules.TitleSize(72, 0f, 24), "a box not laid out yet");
            Assert.AreEqual(72, AnnounceRules.TitleSize(72, float.NaN, 0));
            Assert.AreEqual(1, AnnounceRules.TitleSize(72, 1f, 500));
            for (int length = 1; length < 60; length++)
            {
                int size = AnnounceRules.TitleSize(72, 880f, length);
                Assert.That(size, Is.InRange(1, 72));
                Assert.LessOrEqual(Math.Max(0, length) * size * AnnounceRules.CapitalEm, 880f);
            }
        }
    }
}
