using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Core;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The colour page's rules: the wheel, its bars, the steps of the keys and the colours' names.</summary>
    [TestFixture]
    public class ColourWheelTests
    {
        private static IEnumerable<uint> Colours()
        {
            for (uint r = 0; r <= 255; r += 17)
            for (uint g = 0; g <= 255; g += 17)
            for (uint b = 0; b <= 255; b += 17) yield return r << 16 | g << 8 | b;
        }

        [Test]
        public void EveryColour_ComesBackExactly()
        {
            foreach (uint rgb in Colours())
            {
                Assert.AreEqual(rgb, ColourWheel.ToRgb(ColourWheel.FromRgb(rgb)), ColourWheel.Hex(rgb));
            }
        }

        [Test]
        public void APickedPoint_IsWhereTheMarkerStands()
        {
            for (float h = 0f; h < 360f; h += 7f)
            for (float s = 0.1f; s <= 1f; s += 0.3f)
            {
                ColourWheel.Place(new Hsv(h, s, 1f), out float x, out float y);
                Hsv back = ColourWheel.Pick(x, y, 0.4f);
                Assert.AreEqual(h, back.H, 0.01f);
                Assert.AreEqual(s, back.S, 1e-4f);
                Assert.AreEqual(0.4f, back.V);
            }
            Assert.AreEqual(1f, ColourWheel.Pick(3f, 4f, 1f).S, "past the rim is the rim");
            Assert.AreEqual(0f, ColourWheel.Pick(0f, 0f, 1f).S, "the middle is white");
        }

        [Test]
        public void TheWheelsPicture_ShowsWhatAPressThereGives()
        {
            byte[] wheel = ColourWheel.Render();
            const int Size = ColourWheel.Size;
            Assert.AreEqual(Size * Size * 4, wheel.Length);
            float radius = Size * ColourWheel.RadiusShare, middle = (Size - 1) * 0.5f;
            for (int y = 5; y < Size; y += 11)
            for (int x = 5; x < Size; x += 11)
            {
                float px = (x - middle) / radius, py = (y - middle) / radius;
                float r = (float)Math.Sqrt(px * px + py * py);
                int at = (y * Size + x) * 4;
                if (r > 1.02f)
                {
                    Assert.AreEqual(0, wheel[at + 3], "clear outside");
                    continue;
                }
                if (r > 0.98f) continue;
                uint rgb = ColourWheel.ToRgb(ColourWheel.Pick(px, py, 1f));
                Assert.AreEqual(255, wheel[at + 3]);
                Assert.AreEqual(rgb, (uint)(wheel[at] << 16 | wheel[at + 1] << 8 | wheel[at + 2]));
            }
        }

        [Test]
        public void TheStrips_StartAndEndWhereTheBarsDo()
        {
            var strip = new byte[ColourWheel.StripLength * 4];
            var green = new Hsv(120f, 0.5f, 0.8f);
            int last = strip.Length - 4;

            ColourWheel.BrightnessStrip(green, strip);
            Assert.AreEqual(0, strip[0] + strip[1] + strip[2], "black at the left");
            Assert.AreEqual(255, strip[last + 1]);

            ColourWheel.StrengthStrip(green, strip);
            Assert.AreEqual(strip[0], strip[1], "grey at the left");
            Assert.AreEqual(0, strip[last], "pure at the right");
            Assert.AreEqual(204, strip[last + 1], 1);

            ColourWheel.HueStrip(strip);
            Assert.AreEqual(255, strip[0]);
            Assert.AreEqual(0, strip[1], "red at the left");
            Assert.AreEqual(255, strip[last], "and at the right, round the ring");
            for (int i = 3; i < strip.Length; i += 4) Assert.AreEqual(255, strip[i]);
        }

        [Test]
        public void GoingGreyOrBlack_KeepsTheHue()
        {
            var was = new Hsv(200f, 0.7f, 0.6f);
            Assert.AreEqual(200f, ColourWheel.Keep(was, 0x808080).H);
            Hsv black = ColourWheel.Keep(was, 0x000000);
            Assert.AreEqual(200f, black.H);
            Assert.AreEqual(0.7f, black.S);
            Assert.AreEqual(0f, black.V);
            Assert.AreEqual(0f, ColourWheel.Keep(was, 0xFF0000).H, "a real colour has its own");
        }

        [Test]
        public void TheKeys_ReachEveryStep_AndStopAtTheEnds()
        {
            float share = 0f;
            for (int i = 0; i < 100; i++) share = ColourWheel.StepShare(share, 1, false);
            Assert.AreEqual(1f, share);
            Assert.AreEqual(1f, ColourWheel.StepShare(share, 1, true));
            Assert.AreEqual(0f, ColourWheel.StepShare(0.01f, -1, true));

            Assert.AreEqual(0f, ColourWheel.StepHue(359f, 1, false), "round the ring");
            Assert.AreEqual(359f, ColourWheel.StepHue(0f, -1, false));
            Assert.Greater(ColourWheel.StepHue(10f, 1, true), ColourWheel.StepHue(10f, 1, false), "a held key hurries");
        }

        [Test]
        public void TheFirstColour_IsLiftedOutOfTheDark()
        {
            foreach (GearSlot slot in new[] { GearSlot.Bindings, GearSlot.Straps, GearSlot.Boots })
            {
                Hsv first = ColourWheel.FromRgb(Gear.DefaultColor(slot));
                Hsv hue = ColourWheel.LiftFirst(new Hsv(120f, first.S, first.V), true);
                Assert.GreaterOrEqual(hue.V, 0.45f, slot.ToString());
                Assert.GreaterOrEqual(hue.S, 0.25f, slot.ToString());
            }
            Assert.AreEqual(0.02f, ColourWheel.LiftFirst(new Hsv(120f, 0.02f, 0.9f), false).S, "the wheel's middle is meant pale");
        }

        [Test]
        public void EveryColour_HasAShortName()
        {
            var names = new HashSet<string>();
            foreach (uint rgb in Colours())
            {
                string name = ColourWheel.Name(rgb);
                Assert.That(name.Length, Is.InRange(3, 10), name);
                names.Add(name);
            }
            Assert.Greater(names.Count, 25);

            Assert.AreEqual("BLACK", ColourWheel.Name(0x101010));
            Assert.AreEqual("WHITE", ColourWheel.Name(0xFAFAFA));
            Assert.AreEqual("RED", ColourWheel.Name(0xE02020));
            Assert.AreEqual("BLUE", ColourWheel.Name(0x2050E0));
            Assert.AreEqual("DARK GREEN", ColourWheel.Name(0x105A20));
            Assert.AreEqual("#0A0B0C", ColourWheel.Hex(0x0A0B0C));
        }
    }
}
