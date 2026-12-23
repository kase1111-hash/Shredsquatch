using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The words for a rider on the on-screen touch controls: every prompt fits the HUD's prompt
    /// panel and every footer one line, none of them names a key or a gamepad button, they call
    /// the buttons what the buttons say, the throwing toys' hints pick them while touch is on, and
    /// a row that takes two taps says to tap it again in its own words.
    /// </summary>
    [TestFixture]
    public class UiTouchTextTests
    {
        // The HUD's prompt panel holds two lines of its 28 px text in 840 px
        private const int PromptLines = 2;
        private const int PromptLineLength = 58;

        // A footer is one line on a wide screen; a tall one wraps it
        private const int FooterLength = 72;

        // What only the keyboard and gamepad lines say
        private static readonly string[] KeyWords =
        {
            "SPACE", "ESC", "ENTER", "click", "LMB", "RMB", "W/S", "A/D", "A / D", "Q / E", "1-4",
            "(A)", "(B)", "(X)", "(Y)", "R3", "SELECT", "trigger", "key", "mouse"
        };

        [Test]
        public void Prompts_FitThePromptPanel()
        {
            foreach (string prompt in TouchText.Prompts)
            {
                AssertFitsPanel(prompt);
            }

            // Both throw hint lines at once, the most a touch rider is shown in one go
            AssertFitsPanel(ToyHints.ThrowHint(false, false, false, false, true));
        }

        [Test]
        public void Footers_AreOneLineEach()
        {
            foreach (string footer in TouchText.Footers)
            {
                Assert.IsFalse(string.IsNullOrEmpty(footer));
                Assert.IsFalse(footer.Contains("\n"), footer);
                Assert.LessOrEqual(footer.Length, FooterLength, footer);
            }
        }

        [Test]
        public void TouchLines_NameNoKeys()
        {
            foreach (string line in AllLines())
            {
                foreach (string key in KeyWords)
                {
                    Assert.IsFalse(line.Contains(key), $"\"{line}\" names {key}");
                }
            }
        }

        [Test]
        public void TouchLines_CallTheButtonsWhatTheySay()
        {
            UiScreen touch = TouchLayout.Build(UiFormat.Wide);
            string jump = touch.Find(TouchLayout.JumpLabel).Text;
            string grab = touch.Find(TouchLayout.GrabLabel).Text;
            string throwing = touch.Find(TouchLayout.ThrowLabel).Text;
            string view = touch.Find(TouchLayout.ViewLabel).Text;

            StringAssert.Contains(jump, TouchText.TutorialJump);
            StringAssert.Contains(jump, TouchText.TitleControls);
            StringAssert.Contains(grab, TouchText.TutorialAir);
            StringAssert.Contains(throwing, TouchText.ToyThrow);
            StringAssert.Contains(throwing, TouchText.ToyStun);
            StringAssert.Contains(throwing, TouchText.TitleToyControls);
            StringAssert.Contains("tap short, hold far", TouchText.ToyThrow);
            StringAssert.Contains("tap short, hold far", TouchText.TitleToyControls);
            StringAssert.Contains(view, TouchText.ToyView);
            StringAssert.Contains(view, TouchText.TitleToyControls);

            // The tall layout's buttons say the same
            UiScreen tall = TouchLayout.Build(UiFormat.Tall);
            Assert.AreEqual(jump, tall.Find(TouchLayout.JumpLabel).Text);
            Assert.AreEqual(throwing, tall.Find(TouchLayout.ThrowLabel).Text);

            // AIM takes THROW's place on the button while it aims, so it is no wider
            Assert.IsFalse(string.IsNullOrEmpty(TouchText.AimLabel));
            Assert.LessOrEqual(TouchText.AimLabel.Length, throwing.Length);
        }

        [Test]
        public void ThrowHint_OnTouch_TeachesTheScreensButtons()
        {
            Assert.AreEqual(TouchText.ToyThrow + "\n" + TouchText.ToyView, ToyHints.ThrowHint(false, false, false, false, true));
            Assert.AreEqual(TouchText.ToyThrow, ToyHints.ThrowHint(true, false, true, true, true), "aim not found yet");
            Assert.AreEqual(TouchText.ToyThrow, ToyHints.ThrowHint(false, true, true, true, true), "throw not found yet");
            Assert.AreEqual(TouchText.ToyView, ToyHints.ThrowHint(true, true, true, false, true));

            // There is no crosshair button on the screen, so a touch rider is never waiting on it
            Assert.IsNull(ToyHints.ThrowHint(true, true, false, true, true));
            Assert.AreEqual(TouchText.ToyThrow, ToyHints.ThrowHint(false, true, false, true, true));
        }

        [Test]
        public void ThrowHint_OnKeys_IsAsBefore()
        {
            for (int i = 0; i < 16; i++)
            {
                bool thrown = (i & 1) != 0, aimed = (i & 2) != 0, crosshair = (i & 4) != 0, view = (i & 8) != 0;
                Assert.AreEqual(ToyHints.ThrowHint(thrown, aimed, crosshair, view),
                    ToyHints.ThrowHint(thrown, aimed, crosshair, view, false), $"case {i}");

                string hint = ToyHints.ThrowHint(thrown, aimed, crosshair, view, false);
                if (hint != null) Assert.IsFalse(hint.Contains(TouchText.ToyThrow) || hint.Contains(TouchText.ToyView), hint);
            }
        }

        [Test]
        public void StunHint_FollowsTheControls()
        {
            Assert.AreEqual(ToyHints.Stun, ToyHints.StunHint(false));
            Assert.AreEqual(TouchText.ToyStun, ToyHints.StunHint(true));
        }

        [Test]
        public void Confirms_SayToTapAgainAndWhatTheRowDoes()
        {
            // In the row's place and in its capitals: what the row says, after "TAP AGAIN TO"
            Assert.AreEqual("TAP AGAIN TO " + MenuLayout.BuildPause().Find(MenuLayout.PauseRestart).Text, TouchText.ConfirmRestart);
            Assert.AreEqual("TAP AGAIN TO " + MenuLayout.BuildPause().Find(MenuLayout.PauseEnd).Text, TouchText.ConfirmEnd);
            Assert.AreEqual("TAP AGAIN TO " + MenuLayout.BuildTitle().Find(MenuLayout.TitleQuit).Text, TouchText.ConfirmQuit);
            CollectionAssert.AreEqual(new[] { TouchText.ConfirmRestart, TouchText.ConfirmEnd, TouchText.ConfirmQuit, TouchText.ConfirmReset }, TouchText.Confirms);

            // RESET has half a row, so it says no more than that
            Assert.AreEqual("TAP AGAIN", TouchText.ConfirmReset);

            // ...and the pause page's footer says which rows take two taps
            StringAssert.Contains("RESTART and END RUN take two taps", TouchText.PauseNav);
        }

        [Test]
        public void Pick_TakesTheTouchLineOnlyOnTouch()
        {
            Assert.AreEqual("keys", TouchText.Pick(false, "keys", "touch"));
            Assert.AreEqual("touch", TouchText.Pick(true, "keys", "touch"));
        }

        private static void AssertFitsPanel(string prompt)
        {
            Assert.IsFalse(string.IsNullOrEmpty(prompt));
            string[] lines = prompt.Split('\n');
            Assert.LessOrEqual(lines.Length, PromptLines, prompt);
            foreach (string line in lines)
            {
                Assert.IsFalse(string.IsNullOrEmpty(line), prompt);
                Assert.LessOrEqual(line.Length, PromptLineLength, line);
            }
        }

        private static string[] AllLines()
        {
            var lines = new string[TouchText.Prompts.Length + TouchText.Footers.Length + TouchText.Confirms.Length + 1];
            TouchText.Prompts.CopyTo(lines, 0);
            TouchText.Footers.CopyTo(lines, TouchText.Prompts.Length);
            TouchText.Confirms.CopyTo(lines, TouchText.Prompts.Length + TouchText.Footers.Length);
            lines[lines.Length - 1] = TouchText.AimLabel;
            return lines;
        }
    }
}
