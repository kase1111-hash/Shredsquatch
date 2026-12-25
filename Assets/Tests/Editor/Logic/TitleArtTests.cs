using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The game's name in hairy letters: the same at every call, inside its picture, clear round the letters and
    /// in the hollows that tell them apart even at 48 px high, and as an svg a page can hold.
    /// </summary>
    [TestFixture]
    public class TitleArtTests
    {
        [Test]
        public void EveryLine_IsAShapeInsideThePicture()
        {
            List<TitleArt.Layer> layers = TitleArt.Layers();
            Assert.Greater(layers.Count, 5);
            foreach (TitleArt.Layer layer in layers)
            {
                Assert.IsNotEmpty(layer.Name);
                Assert.IsNotEmpty(layer.Shape, layer.Name + " draws nothing");
                foreach (float[] line in layer.Shape)
                {
                    Assert.GreaterOrEqual(line.Length, 6, layer.Name);
                    Assert.AreEqual(0, line.Length % 2, layer.Name);
                    for (int i = 0; i < line.Length; i += 2)
                    {
                        // False for a NaN too
                        Assert.IsTrue(line[i] > 1f && line[i] < TitleArt.Width - 1f, $"{layer.Name}: x {line[i]} is cut off");
                        Assert.IsTrue(line[i + 1] > 1f && line[i + 1] < TitleArt.Height - 1f, $"{layer.Name}: y {line[i + 1]} is cut off");
                    }
                }
            }
        }

        [Test]
        public void ItIsTheSamePictureEveryTime_AndEitherWayUp()
        {
            byte[] once = TitleArt.Paint(320, 40), again = TitleArt.Paint(320, 40), down = TitleArt.Paint(320, 40, true);
            CollectionAssert.AreEqual(once, again);
            Assert.AreEqual(320 * 40 * 4, once.Length);
            for (int y = 0; y < 40; y++)
            {
                CollectionAssert.AreEqual(once.Skip(y * 1280).Take(1280), down.Skip((39 - y) * 1280).Take(1280), "row " + y);
            }
            Assert.Throws<ArgumentOutOfRangeException>(() => TitleArt.Paint(0, 40));
        }

        [Test]
        public void At48PixelsHigh_EveryLetterStandsByItself()
        {
            const int width = 384, height = 48;
            byte[] pixels = TitleArt.Paint(width, height, true);
            float Alpha(int x, int y) => pixels[(y * width + x) * 4 + 3] / 255f;

            // Something clear at the edges, something solid between
            for (int x = 0; x < width; x++) Assert.Less(Alpha(x, 0), 0.05f, "over the letters");

            // Between two letters there is a column with less in it than in the letters beside it
            float most = 0f;
            var full = new float[width];
            for (int x = 0; x < width; x++)
            {
                // The upper half of the letters: hair and the foot reach over into the next one lower down
                for (int y = 12; y < 26; y++) full[x] += Bright(pixels, y * width + x);
                most = Math.Max(most, full[x]);
            }
            int gaps = 0;
            bool low = true;
            for (int x = 0; x < width; x++)
            {
                bool now = full[x] < most * 0.22f;
                if (now && !low) gaps++;
                low = now;
            }
            // Eleven between the letters and one after the last; the T is thin below its arms
            Assert.GreaterOrEqual(gaps, TitleArt.Word.Length - 1, "letters grown together");
        }

        /// <summary>How much of a pixel is hair or snow in the light, and not rim, shadow or background.</summary>
        private static float Bright(byte[] pixels, int i)
        {
            return pixels[i * 4] / 255f * (pixels[i * 4 + 3] / 255f);
        }

        [Test]
        public void NoLetterStandsApart_AndNoneOverItsNeighbour()
        {
            // The rim has the outside of each letter in the order of the word, and the holes in it after it
            var letters = new List<float[]>();
            foreach (float[] line in TitleArt.Layers().First(l => l.Name == "rim").Lines)
            {
                if (letters.Count == 0 || Reach(line, 1) > Reach(letters[letters.Count - 1], 1)) letters.Add(line);
            }
            Assert.AreEqual(TitleArt.Word.Length, letters.Count);

            for (int i = 0; i + 1 < letters.Count; i++)
            {
                // Where the two come nearest to each other, band by band down the picture
                float nearest = float.MaxValue;
                for (int y = 0; y < TitleArt.Height; y += Band) nearest = Math.Min(nearest, -Reach(letters[i + 1], -1, y) - Reach(letters[i], 1, y));
                string pair = TitleArt.Word.Substring(i, 2);
                Assert.Less(nearest, 14f, pair + " fall apart");
                Assert.Greater(nearest, -14f, pair + " are grown into each other");
            }
        }

        private const int Band = 16;

        /// <summary>How far a line goes to the right (side 1) or to the left (-1), in all or in one band; next to nothing where it is not.</summary>
        private static float Reach(float[] line, int side, int from = -1)
        {
            float far = -1e6f;
            for (int i = 0; i < line.Length; i += 2)
            {
                if (from < 0 || (line[i + 1] >= from && line[i + 1] < from + Band)) far = Math.Max(far, side * line[i]);
            }
            return far;
        }

        [Test]
        public void TheHollowsStayOpen()
        {
            // The middle of the D and of the R's head, in shares of the picture's width and height
            const int width = 1024, height = 128;
            byte[] pixels = TitleArt.Paint(width, height, true);
            int open = 0;
            for (int i = 3; i < pixels.Length; i += 4)
            {
                int x = i / 4 % width, y = i / 4 / width;
                bool d = x > 374 && x < 387 && y > 55 && y < 75;
                bool r = x > 211 && x < 223 && y > 51 && y < 59;
                if (!d && !r) continue;
                Assert.Less(pixels[i], 160, $"{x}, {y}");     // the shadow may fall there
                open++;
            }
            Assert.Greater(open, 250);
        }

        [Test]
        public void TheSvg_IsWellFormed_SmallAndNeedsNothingElse()
        {
            string svg = TitleArt.ToSvg();
            Assert.AreEqual(svg, TitleArt.ToSvg());
            Assert.Less(svg.Length, 60000);
            StringAssert.DoesNotContain("{{", svg);
            StringAssert.DoesNotContain("NaN", svg);
            StringAssert.DoesNotContain("E-", svg);

            XElement root = XDocument.Parse(svg).Root;
            Assert.AreEqual("svg", root.Name.LocalName);
            Assert.AreEqual($"0 0 {TitleArt.Width} {TitleArt.Height}", root.Attribute("viewBox").Value);

            List<TitleArt.Layer> layers = TitleArt.Layers();
            List<XElement> drawn = root.Elements().Where(e => e.Name.LocalName != "defs").ToList();
            Assert.AreEqual(layers.Count, drawn.Count);
            var ids = new HashSet<string>(root.Descendants().Attributes("id").Select(a => "#" + a.Value));
            for (int i = 0; i < drawn.Count; i++)
            {
                if (layers[i].Of != null)
                {
                    Assert.IsTrue(ids.Contains(drawn[i].Attribute("href").Value), "a shadow of nothing");
                    continue;
                }
                Assert.AreEqual(layers[i].Lines.Count, drawn[i].Attribute("d").Value.Count(c => c == 'z'), layers[i].Name);
                string fill = drawn[i].Attribute("fill").Value;
                Assert.IsTrue(fill.StartsWith("#") || ids.Contains(fill.Substring(4, fill.Length - 5)), fill);
            }
        }
    }
}
