using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>A receipt longer than the screen: standing while it prints, then back to its head, then the player's.</summary>
    [TestFixture]
    public class ReceiptSlideTests
    {
        private const float Frame = 1f / 60f;

        private static void Run(ReceiptSlide slide, float seconds, float tooLong, bool printed, float held = 0f, float dt = Frame)
        {
            for (float t = 0f; t < seconds; t += dt) slide.Step(dt, tooLong, printed, held, 0f);
        }

        [Test]
        public void ItStandsWhileItPrints_ThenShowsItsHeadByItself()
        {
            foreach (float fps in new[] { 24f, 60f, 240f })
            {
                var slide = new ReceiptSlide();
                slide.Start();
                for (int i = 0; i < 60; i++)
                {
                    slide.Step(1f / fps, i * 5f, false, 1f, 40f);
                    Assert.AreEqual(0f, slide.Down, "printing: the newest line shows, whatever is held");
                }

                Run(slide, ReceiptSlide.RestSeconds - 0.1f, 300f, true, 0f, 1f / fps);
                Assert.AreEqual(0f, slide.Down, "a moment for the last lines");
                float before = 0f;
                for (float t = 0f; t < ReceiptSlide.SlideSeconds + 0.2f; t += 1f / fps)
                {
                    slide.Step(1f / fps, 300f, true, 0f, 0f);
                    Assert.GreaterOrEqual(slide.Down, before);
                    before = slide.Down;
                }
                Assert.AreEqual(300f, slide.Down, 0.01f, fps + " fps: the head shows");
            }
        }

        [Test]
        public void AShortOne_NeverMoves()
        {
            var slide = new ReceiptSlide();
            slide.Start();
            Run(slide, 4f, -200f, true);
            Assert.AreEqual(0f, slide.Down);
            slide.Step(Frame, -200f, true, 1f, 500f);
            slide.Step(Frame, float.NaN, true, 1f, 500f);
            Assert.AreEqual(0f, slide.Down);
        }

        [Test]
        public void ThePlayerMovesIt_AndItStaysWhereItIsPut()
        {
            var slide = new ReceiptSlide();
            slide.Start();
            Run(slide, 3f, 300f, true);
            slide.Step(Frame, 300f, true, 0f, -120f);
            Assert.AreEqual(180f, slide.Down, 0.01f, "a finger pushed it up 120");
            Run(slide, 5f, 300f, true);
            Assert.AreEqual(180f, slide.Down, 0.01f, "no sliding by itself any more");
            Run(slide, 1f, 300f, true, -1f);
            Assert.AreEqual(0f, slide.Down, "down to its foot and no further");
            Run(slide, 1f, 300f, true, 1f);
            Assert.AreEqual(300f, slide.Down, "up to its head and no further");

            // Moved before it slid: it does not slide after all
            slide.Start();
            slide.Step(Frame, 300f, true, 0f, 50f);
            Run(slide, 3f, 300f, true);
            Assert.AreEqual(50f, slide.Down, 0.01f);
        }

        [Test]
        public void ATurnedScreen_KeepsTheHeadInSight_AndAHitchIsNoTime()
        {
            var slide = new ReceiptSlide();
            slide.Start();
            Run(slide, 3f, 300f, true);
            slide.Step(Frame, 420f, true, 0f, 0f);
            Assert.AreEqual(420f, slide.Down, 0.01f);
            slide.Step(Frame, 420f, true, 0f, 5f);
            slide.Step(Frame, 100f, true, 0f, 0f);
            Assert.AreEqual(100f, slide.Down, 0.01f);
            slide.Step(Frame, 500f, true, 0f, 0f);
            Assert.AreEqual(500f, slide.Down, 0.01f);

            slide.Start();
            slide.Step(10f, 300f, true, 0f, 0f);
            Assert.AreEqual(0f, slide.Down);
        }
    }
}
