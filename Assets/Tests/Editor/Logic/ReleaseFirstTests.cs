using NUnit.Framework;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The press that closed a page is no jump: the button waits for its first release.</summary>
    [TestFixture]
    public class ReleaseFirstTests
    {
        [Test]
        public void TheButtonThatClosedThePage_IsIgnoredUntilItIsLetGo()
        {
            var button = new ReleaseFirst();
            button.Page();
            button.Page();

            // Down on the page's last frame, and for six frames of the ride
            for (int i = 0; i < 6; i++) Assert.IsTrue(button.Ignores(true, false), "frame " + i);
            Assert.IsFalse(button.Ignores(false, false), "let go: nothing to ignore");
            Assert.IsFalse(button.Ignores(true, true), "and the next press is a jump");
            Assert.IsFalse(button.Ignores(true, false));
        }

        [Test]
        public void AFreshPress_CountsAtOnce()
        {
            // Nothing held as the page closed (a click, ENTER), and a jump in the very first frame
            var button = new ReleaseFirst();
            button.Page();
            Assert.IsFalse(button.Ignores(true, true));
            Assert.IsFalse(button.Ignores(true, false), "and holds");
        }

        [Test]
        public void InTheCount_ANewPressIsTheRides_AndTheOldOneIsNot()
        {
            var button = new ReleaseFirst();
            button.Page();
            for (int i = 0; i < 5; i++) button.Count(true);
            Assert.IsTrue(button.Ignores(true, false), "held since the page");

            button.Page();
            button.Count(true);
            button.Count(false);
            button.Count(true);
            Assert.IsFalse(button.Ignores(true, false), "let go and pressed again while it was counted");
        }

        [Test]
        public void WithNoPage_NothingIsIgnored()
        {
            var button = new ReleaseFirst();
            Assert.IsFalse(button.Ignores(true, false));
            Assert.IsFalse(button.Waiting);
        }

        [Test]
        public void EveryPage_StartsItAgain()
        {
            var button = new ReleaseFirst();
            button.Page();
            Assert.IsFalse(button.Ignores(false, false));
            button.Page();
            Assert.IsTrue(button.Waiting);
            Assert.IsTrue(button.Ignores(true, false));
        }
    }
}
