using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>3, 2, 1 before a stopped ride goes on: when it is needed, how long it takes and where it stands.</summary>
    [TestFixture]
    public class CountInTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void ItIsForARiderAtSpeed()
        {
            Assert.IsFalse(CountIn.Needed(0f));
            Assert.IsFalse(CountIn.Needed(9.9f), "as good as standing");
            Assert.IsTrue(CountIn.Needed(10f));
            Assert.IsTrue(CountIn.Needed(140f));
        }

        [Test]
        public void ItCountsThreeTwoOne_SixTenthsOfASecondEach()
        {
            var count = new CountIn();
            count.Start();
            var shown = new List<string> { count.Word };
            float time = 0f;
            bool through = false;
            while (!through && time < 10f)
            {
                through = count.Step(Frame);
                time += Frame;
                if (!through && shown[shown.Count - 1] != count.Word) shown.Add(count.Word);
            }
            CollectionAssert.AreEqual(new[] { "3", "2", "1" }, shown);
            Assert.AreEqual(1.8f, time, 2f * Frame);
            Assert.AreEqual(1, count.Shown, "never 0");
        }

        [Test]
        public void AHitch_SwallowsNoNumber_AndEachCountIsAWholeOne()
        {
            var count = new CountIn();
            count.Start();
            Assert.IsFalse(count.Step(5f));
            Assert.AreEqual(3, count.Shown);
            Assert.IsFalse(count.Step(0f));
            for (int i = 0; i < 6; i++) count.Step(0.1f);
            Assert.AreEqual(2, count.Shown);

            count.Start();
            Assert.AreEqual(3, count.Shown, "from the top again");
            Assert.IsFalse(count.Step(Frame));
        }

        [Test]
        public void TheNumber_IsInsideEveryScreen_AndClearOfThePauseButton()
        {
            foreach (float[] c in new[]
            {
                new[] { 1920f, 1080f }, new[] { 1610f, 1288f }, new[] { 2217f, 935f }, new[] { 2600f, 935f },
                new[] { 1080f, 1920f }, new[] { 900f, 2304f }, new[] { 1607f, 1290f }
            })
            foreach (bool phone in new[] { false, true })
            {
                UiFormat format = UiFormats.For(c[0], c[1]);
                UiScreen page = MenuLayout.BuildCountIn(format, phone);
                Assert.AreEqual(1, page.Nodes.Count, "nothing lies over the slope but the number");
                UiNode number = page.Find(MenuLayout.CountInNumber);
                Assert.IsFalse(number.Hidden);
                UiRect box = UiLayoutSolver.Solve(page, c[0], c[1])[number.Id];
                string at = c[0] + "x" + c[1];
                Assert.IsTrue(box.Inside(new UiRect(0f, 0f, c[0], c[1])), at);
                Assert.GreaterOrEqual(box.H, 1.15f * number.FontSize, at);
                Assert.IsFalse(box.Overlaps(UiLayoutSolver.Solve(TouchLayout.Build(format), c[0], c[1])[TouchLayout.Pause]), at);
            }
            Assert.IsEmpty(MenuLayout.CountInItems, "and nothing on it takes a tap");
        }

        [Test]
        public void TheSecondPressesWords_FitTheirRows()
        {
            foreach (UiFormat format in new[] { UiFormat.Wide, UiFormat.Tall })
            foreach (bool phone in new[] { false, true })
            {
                UiScreen pause = MenuLayout.BuildPause(format, phone);
                Dictionary<string, UiRect> r = format == UiFormat.Wide
                    ? UiLayoutSolver.Solve(pause, 1920f, 1080f) : UiLayoutSolver.Solve(pause, 1080f, 1920f);
                Assert.LessOrEqual(PauseText.ConfirmRestart.Length * pause.Find(MenuLayout.PauseRestart).FontSize * 0.62f, r[MenuLayout.PauseRestart].W);
                Assert.LessOrEqual(PauseText.ConfirmEnd.Length * pause.Find(MenuLayout.PauseEnd).FontSize * 0.62f, r[MenuLayout.PauseEnd].W);
            }
        }
    }
}
