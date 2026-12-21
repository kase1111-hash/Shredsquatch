using NUnit.Framework;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The UI's generated sprites: every name draws, at a size a WebGL texture is happy with,
    /// and each shape is the one its name promises (a hollow ring, ticks on the diagonals, a
    /// nine-sliced bubble, a tail pointing down, an arrow pointing right, the touch controls' ring
    /// and disc).
    /// </summary>
    [TestFixture]
    public class UiToySpritesTests
    {
        [Test]
        public void EveryName_Renders()
        {
            foreach (string name in ToySprites.All)
            {
                SpriteImage image = ToySprites.Render(name);
                Assert.IsNotNull(image, name);
                Assert.AreEqual(name, image.Name);
                Assert.IsTrue(IsPowerOfTwo(image.Width) && IsPowerOfTwo(image.Height), name + " is a power of two");
                Assert.AreEqual(image.Width * image.Height * 4, image.Pixels.Length, name);

                // Something drawn, and somewhere clear
                bool opaque = false;
                bool clear = false;
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        byte alpha = image.Alpha(x, y);
                        opaque |= alpha > 200;
                        clear |= alpha == 0;
                    }
                }
                Assert.IsTrue(opaque, name + " draws nothing");
                Assert.IsTrue(clear, name + " fills its whole square");
            }
        }

        [Test]
        public void UnknownNames_DrawNothing()
        {
            Assert.IsNull(ToySprites.Render("no such sprite"));
            Assert.IsNull(ToySprites.Render(null));
        }

        [Test]
        public void CrosshairRing_IsHollowWithADarkRim()
        {
            SpriteImage ring = ToySprites.Render(ToySprites.CrossRing);
            int c = ring.Width / 2;
            Assert.IsTrue(ring.Mipmaps, "drawn smaller than its pixels");

            // Clear in the middle, so the dot and the slope show through
            Assert.AreEqual(0, ring.Alpha(c, c));
            Assert.AreEqual(0, ring.Alpha(c + 8, c));

            // A white line at its radius...
            Assert.AreEqual(255, ring.Alpha(c + 18, c));
            Assert.AreEqual(255, ring.White(c + 18, c));

            // ...edged in dark, so a white crosshair still shows on white snow
            byte rimAlpha = ring.Alpha(c + 21, c);
            Assert.Greater(rimAlpha, 60);
            Assert.Less(ring.White(c + 21, c), 80);

            Assert.AreEqual(0, ring.Alpha(0, 0));
        }

        [Test]
        public void CrosshairDot_IsSolidInTheMiddle()
        {
            SpriteImage dot = ToySprites.Render(ToySprites.CrossDot);
            int c = dot.Width / 2;
            Assert.AreEqual(255, dot.Alpha(c, c));
            Assert.AreEqual(255, dot.White(c, c));
            Assert.AreEqual(0, dot.Alpha(0, 0));
        }

        [Test]
        public void HitMarker_TicksOnlyOnTheDiagonals()
        {
            SpriteImage hit = ToySprites.Render(ToySprites.CrossHit);
            int c = hit.Width / 2;

            // On each diagonal, between its inner and outer radius
            int d = (int)(30f * 0.7071f);
            Assert.AreEqual(255, hit.Alpha(c + d, c + d));
            Assert.AreEqual(255, hit.Alpha(c - d - 1, c + d));
            Assert.AreEqual(255, hit.Alpha(c + d, c - d - 1));
            Assert.AreEqual(255, hit.Alpha(c - d - 1, c - d - 1));

            // Nothing on the axes or in the middle, where the ring and the dot are
            Assert.AreEqual(0, hit.Alpha(c + 28, c));
            Assert.AreEqual(0, hit.Alpha(c, c + 28));
            Assert.AreEqual(0, hit.Alpha(c, c));
        }

        [Test]
        public void ReloadArc_RingsOutsideTheReticle()
        {
            SpriteImage arc = ToySprites.Render(ToySprites.CrossArc);
            SpriteImage ring = ToySprites.Render(ToySprites.CrossRing);
            int c = arc.Width / 2;

            Assert.AreEqual(255, arc.Alpha(c + 28, c));
            Assert.AreEqual(0, arc.Alpha(c + 18, c), "clear of the reticle's line");
            Assert.AreEqual(0, ring.Alpha(c + 28, c), "the reticle is clear of the arc");
        }

        [Test]
        public void Bubble_IsANineSlicedRoundedBox()
        {
            SpriteImage bubble = ToySprites.Render(ToySprites.Bubble);
            int size = bubble.Width;
            Assert.AreEqual(ToySprites.BubbleBorder, bubble.Border);
            Assert.Greater(ToySprites.BubbleBorder, ToySprites.BubbleRadius, "the corner's curve stays inside the slice border");
            Assert.Less(2 * ToySprites.BubbleBorder, size);

            // Round corners, solid sides and middle
            Assert.AreEqual(0, bubble.Alpha(0, 0));
            Assert.AreEqual(0, bubble.Alpha(size - 1, size - 1));
            Assert.AreEqual(255, bubble.Alpha(size / 2, size / 2));
            Assert.AreEqual(255, bubble.Alpha(0, size / 2));
            Assert.AreEqual(255, bubble.Alpha(size / 2, 0));

            // The part between the borders is stretched, so every row and column of it must match
            int b = ToySprites.BubbleBorder;
            for (int i = 0; i < size; i++)
            {
                for (int k = b; k < size - b; k++)
                {
                    Assert.AreEqual(bubble.Alpha(size / 2, i), bubble.Alpha(k, i), $"row {i}");
                    Assert.AreEqual(bubble.Alpha(i, size / 2), bubble.Alpha(i, k), $"column {i}");
                }
            }
        }

        [Test]
        public void Tail_NarrowsDownToItsTip()
        {
            SpriteImage tail = ToySprites.Render(ToySprites.Tail);
            int mid = tail.Width / 2;

            // Full at the top, where it joins the bubble; clear below the tip
            Assert.AreEqual(255, tail.Alpha(mid, tail.Height - 1));
            Assert.AreEqual(0, tail.Alpha(mid, 0));
            Assert.Greater(SolidCount(tail, tail.Height - 4), SolidCount(tail, tail.Height / 2));
            Assert.Greater(SolidCount(tail, tail.Height / 2), SolidCount(tail, 10));
            Assert.Greater(SolidCount(tail, 10), 0);
        }

        [Test]
        public void Arrow_PointsRight()
        {
            SpriteImage arrow = ToySprites.Render(ToySprites.Arrow);
            int mid = arrow.Height / 2;
            Assert.AreEqual(255, arrow.Alpha(12, mid));
            Assert.AreEqual(0, arrow.Alpha(2, arrow.Height - 2));
            Assert.AreEqual(0, arrow.Alpha(arrow.Width - 2, arrow.Height - 2));

            // Wide at its back, a point at the front
            Assert.Greater(SolidColumn(arrow, 10), SolidColumn(arrow, 20));
            Assert.Greater(SolidColumn(arrow, 20), SolidColumn(arrow, 26));
        }

        [Test]
        public void Chip_AndGlow_AreSoftShapes()
        {
            SpriteImage chip = ToySprites.Render(ToySprites.Chip);
            Assert.AreEqual(255, chip.Alpha(chip.Width / 2, chip.Height / 2));
            Assert.AreEqual(0, chip.Alpha(0, 0));

            // The glint sits on the face, toward the top left, never past the chip's edge
            SpriteImage shine = ToySprites.Render(ToySprites.ChipShine);
            Assert.Greater(shine.Alpha(12, 21), shine.Alpha(20, 10));
            for (int y = 0; y < shine.Height; y++)
            {
                for (int x = 0; x < shine.Width; x++)
                {
                    if (chip.Alpha(x, y) == 0) Assert.AreEqual(0, shine.Alpha(x, y), $"shine off the chip at {x},{y}");
                }
            }

            SpriteImage glow = ToySprites.Render(ToySprites.Glow);
            int c = glow.Width / 2;
            Assert.Greater(glow.Alpha(c, c), 240);
            int previous = 256;
            for (int x = c; x < glow.Width; x++)
            {
                Assert.LessOrEqual(glow.Alpha(x, c), previous, $"glow at {x}");
                previous = glow.Alpha(x, c);
            }
            Assert.AreEqual(0, glow.Alpha(0, 0));
        }

        [Test]
        public void TouchRing_IsHollowWithADarkRim()
        {
            SpriteImage ring = ToySprites.Render(ToySprites.TouchRing);
            int c = ring.Width / 2;
            Assert.AreEqual(ToySprites.TouchPixels, ring.Width);
            Assert.IsTrue(ring.Mipmaps, "drawn at many sizes");

            // Clear inside, so the slope shows through the stick
            Assert.AreEqual(0, ring.Alpha(c, c));
            Assert.AreEqual(0, ring.Alpha(c + 40, c));

            // A white line near its edge, edged in dark so it still shows on white snow
            Assert.AreEqual(255, ring.Alpha(c + 58, c));
            Assert.AreEqual(255, ring.White(c + 58, c));
            Assert.Greater(ring.Alpha(c + 62, c), 60);
            Assert.Less(ring.White(c + 62, c), 80);
            Assert.AreEqual(0, ring.Alpha(0, 0));
        }

        [Test]
        public void TouchDisc_HasAFainterFaceInASolidEdge()
        {
            SpriteImage disc = ToySprites.Render(ToySprites.TouchDisc);
            int c = disc.Width / 2;
            Assert.AreEqual(ToySprites.TouchPixels, disc.Width);
            Assert.IsTrue(disc.Mipmaps, "drawn at many sizes");

            // An even white face that lets some of the slope through...
            byte face = disc.Alpha(c, c);
            Assert.AreEqual((int)(ToySprites.TouchFaceAlpha * 255f + 0.5f), face);
            Assert.AreEqual(255, disc.White(c, c));
            for (int x = c; x < c + 54; x++)
            {
                Assert.AreEqual(face, disc.Alpha(x, c), $"face at {x}");
            }

            // ...inside a solid white band at its edge, and a dark rim outside that
            Assert.AreEqual(255, disc.Alpha(c + 58, c));
            Assert.AreEqual(255, disc.White(c + 58, c));
            Assert.Greater(disc.Alpha(c + 61, c), 60);
            Assert.Less(disc.White(c + 61, c), 80);
            Assert.AreEqual(0, disc.Alpha(0, 0));
            Assert.AreEqual(0, disc.Alpha(disc.Width - 1, c));
        }

        [Test]
        public void TouchRing_FillsRoundTheDiscsEdge()
        {
            // JUMP's charge is the ring stretched over the button's disc, so wherever the ring's
            // line is solid the disc's edge band is too: the charge never crosses the label
            SpriteImage ring = ToySprites.Render(ToySprites.TouchRing);
            SpriteImage disc = ToySprites.Render(ToySprites.TouchDisc);
            Assert.AreEqual(disc.Width, ring.Width);
            Assert.AreEqual(disc.Height, ring.Height);

            for (int y = 0; y < ring.Height; y++)
            {
                for (int x = 0; x < ring.Width; x++)
                {
                    if (ring.Alpha(x, y) >= 250) Assert.GreaterOrEqual(disc.Alpha(x, y), 250, $"ring off the disc's edge at {x},{y}");
                }
            }
        }

        [Test]
        public void Distances_AreSignedAndExact()
        {
            Assert.AreEqual(-10f, ToySprites.RoundedBoxDistance(0f, 0f, 10f, 10f, 2f), 1e-4f);
            Assert.AreEqual(2f, ToySprites.RoundedBoxDistance(12f, 0f, 10f, 10f, 2f), 1e-4f);
            Assert.AreEqual(2f * 1.41421356f - 2f, ToySprites.RoundedBoxDistance(10f, 10f, 10f, 10f, 2f), 1e-4f);

            float[] xs = { 0f, 10f, 10f, 0f };
            float[] ys = { 0f, 0f, 10f, 10f };
            Assert.AreEqual(-5f, ToySprites.PolygonDistance(5f, 5f, xs, ys), 1e-4f);
            Assert.AreEqual(3f, ToySprites.PolygonDistance(13f, 5f, xs, ys), 1e-4f);
            Assert.AreEqual(5f, ToySprites.PolygonDistance(13f, 14f, xs, ys), 1e-4f);

            // A segment that is a point is that point
            Assert.AreEqual(5f, ToySprites.SegmentDistance(3f, 4f, 0f, 0f, 0f, 0f), 1e-4f);
        }

        private static bool IsPowerOfTwo(int value)
        {
            return value > 0 && (value & (value - 1)) == 0;
        }

        private static int SolidCount(SpriteImage image, int y)
        {
            int count = 0;
            for (int x = 0; x < image.Width; x++)
            {
                if (image.Alpha(x, y) > 128) count++;
            }
            return count;
        }

        private static int SolidColumn(SpriteImage image, int x)
        {
            int count = 0;
            for (int y = 0; y < image.Height; y++)
            {
                if (image.Alpha(x, y) > 128) count++;
            }
            return count;
        }
    }
}
