using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    [TestFixture]
    public class TutorialTextTests
    {
        [Test]
        public void Prompts_FitThePromptPanel()
        {
            foreach (string prompt in TutorialText.Prompts)
            {
                string[] lines = prompt.Split('\n');
                Assert.LessOrEqual(lines.Length, 2, prompt);
                foreach (string line in lines)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(line), prompt);
                    Assert.LessOrEqual(line.Length, TutorialText.LineLength, line);
                }
            }
        }

        [Test]
        public void Prompts_NameTheControlsAsTheyAreNow()
        {
            StringAssert.Contains("(X)", TutorialText.Steer, "X tucks");
            StringAssert.Contains("jump", TutorialText.Steer, "holding jump tucks");
            StringAssert.DoesNotContain("trigger", TutorialText.Steer, "the right trigger throws now");
            StringAssert.Contains("hold Q / E", TutorialText.Steer, "the bumpers' keys carve while they are held");
            StringAssert.Contains("LB / RB", TutorialText.Air, "the bumpers rodeo");
            StringAssert.DoesNotContain("on their own", TutorialText.Jump, "kickers wait for a jump");
            StringAssert.DoesNotContain("ramp", TutorialText.Air, "flips go anywhere in the air");
            foreach (string touch in new[] { TouchText.TutorialJump, TouchText.TutorialAir })
            {
                StringAssert.DoesNotContain("on their own", touch);
                StringAssert.DoesNotContain("ramp", touch);
            }
            StringAssert.Contains("JUMP", TouchText.TutorialSteer, "holding JUMP tucks on touch too");
            StringAssert.Contains("gamepad", TouchText.TutorialAir, "no rodeo on the touch controls");
            StringAssert.Contains("rodeo", TutorialText.Air, "the bumpers' rodeo is taught in the air line");
            foreach (string jump in new[] { TutorialText.Jump, TouchText.TutorialJump })
            {
                StringAssert.Contains("green band", jump, "the takeoff zone is drawn as a lime band at the lip");
            }
        }

        [Test]
        public void ARunTakenUpFarDown_SkipsTheStepsItHasPassed()
        {
            float[] from = TutorialText.StepsFromKm;
            for (int i = 1; i < from.Length; i++) Assert.Less(from[i - 1], from[i], "in order");

            Assert.AreEqual(1, TutorialText.FirstStepAhead(0.05f), "steering has been told");
            Assert.AreEqual(1, TutorialText.FirstStepAhead(0.119f));
            Assert.AreEqual(2, TutorialText.FirstStepAhead(0.12f));
            Assert.AreEqual(4, TutorialText.FirstStepAhead(1f));
            Assert.AreEqual(from.Length, TutorialText.FirstStepAhead(8.2f), "nothing left to tell");
        }
    }
}
