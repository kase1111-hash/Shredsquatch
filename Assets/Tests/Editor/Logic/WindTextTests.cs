using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The wind's arrows on the HUD's line under the distance, and the advice that comes with the first gust.</summary>
    [TestFixture]
    public class WindTextTests
    {
        [Test]
        public void TheArrows_StandOnTheSideTheyPointTo()
        {
            Assert.AreEqual("STORM MODE", WindText.Label("STORM MODE", 0));
            Assert.AreEqual("STORM MODE  >", WindText.Label("STORM MODE", WindText.Steady));
            Assert.AreEqual("STORM MODE  >>", WindText.Label("STORM MODE", WindText.Coming));
            Assert.AreEqual("<<<  STORM HARD", WindText.Label("STORM HARD", -WindText.Most));

            string[] labels = WindText.Labels("STORM EASY");
            for (int wind = -WindText.Most; wind <= WindText.Most; wind++)
                Assert.AreEqual(WindText.Label("STORM EASY", wind), labels[wind + WindText.Most]);
        }

        [Test]
        public void TheAdvice_IsToSteerAgainstIt()
        {
            Assert.AreEqual("The wind pushes right. Steer left!", WindText.Advice(true));
            Assert.AreEqual("The wind pushes left. Steer right!", WindText.Advice(false));
        }

        // Ems of the regular face each glyph takes, as in PhoneLayoutTests' measure
        private static float Em(char c)
        {
            switch (c)
            {
                case ' ': return 0.278f;
                case '<': case '>': return 0.584f;
                case 'S': case 'E': case 'A': case 'Y': return 0.667f;
                case 'T': return 0.611f;
                case 'O': return 0.778f;
                case 'R': case 'H': case 'D': return 0.722f;
                case 'M': return 0.833f;
                default: Assert.Fail("not measured: " + c); return 0f;
            }
        }

        [Test]
        public void TheLongestLine_FitsEveryLayout()
        {
            float widest = 0f;
            foreach (Difficulty difficulty in new[] { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard })
            {
                float ems = 0f;

                // Bold widens a glyph by a 24th of the size, and whole pixels add a little again
                foreach (char c in WindText.Label(DifficultyText.Hud(GameMode.Storm, difficulty), WindText.Most)) ems += Em(c) + 1f / 24f;
                widest = System.Math.Max(widest, ems * 1.025f);
            }

            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            {
                foreach (bool phone in new[] { false, true })
                {
                    UiNode node = HudLayout.Build(format, phone).Find(HudLayout.ModeLabel);
                    Assert.LessOrEqual(widest * node.FontSize, node.W, $"{format}, phone: {phone}");
                }
            }
        }
    }
}
