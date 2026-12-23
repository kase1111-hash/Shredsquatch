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
    }
}
