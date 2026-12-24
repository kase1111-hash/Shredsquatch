using System;
using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The spray of glints over a page: up and out, inside its reach, and gone in under two seconds.</summary>
    [TestFixture]
    public class GlintSprayTests
    {
        private const float Reach = 700f;

        [Test]
        public void ItComesOutOfNothing_AndEndsInNothing()
        {
            for (int i = 0; i < GlintSpray.Count; i++)
            {
                Assert.AreEqual(0f, GlintSpray.At(i, 0f, Reach).Alpha, 1e-4f);
                Assert.AreEqual(0f, GlintSpray.At(i, GlintSpray.Seconds, Reach).Alpha, 1e-4f);
                Assert.That(GlintSpray.At(i, 0.5f, Reach).Colour, Is.InRange(0, 2));
            }
            Assert.Less(GlintSpray.Seconds, 2f, "brief");
        }

        [Test]
        public void ItFliesOutSmoothly_WithinItsReach()
        {
            int up = 0;
            float widest = 0f;
            for (int i = 0; i < GlintSpray.Count; i++)
            {
                SprayedGlint was = default;
                for (float t = 0.25f; t < GlintSpray.Seconds; t += 1f / 60f)
                {
                    SprayedGlint glint = GlintSpray.At(i, t, Reach);
                    if (glint.Alpha <= 0f) break;
                    Assert.IsFalse(float.IsNaN(glint.X + glint.Y + glint.Half + glint.Turn));
                    Assert.That(glint.Alpha, Is.InRange(0f, 1f));
                    Assert.That(glint.Half, Is.InRange(4f, 32f));
                    Assert.Less(MathF.Abs(glint.X), Reach + 20f);
                    if (was.Alpha > 0f) Assert.Less(MathF.Abs(glint.X - was.X) + MathF.Abs(glint.Y - was.Y), 90f, "no jump");
                    widest = MathF.Max(widest, MathF.Abs(glint.X));
                    was = glint;
                }
                if (GlintSpray.At(i, 0.45f, Reach).Y > 0f) up++;
            }
            Assert.Greater(up, GlintSpray.Count / 2, "most of it goes up");
            Assert.Greater(widest, Reach * 0.5f);
        }
    }
}
