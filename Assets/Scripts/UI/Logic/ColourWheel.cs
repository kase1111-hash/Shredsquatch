using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The colour page's rules: a wheel of hues with white in the middle, how a point on it and a
    /// colour go together, the strips on the three bars, and what a colour is called. The page keeps
    /// the Hsv while it is open: a colour gone grey or black no longer says which hue it had. No
    /// UnityEngine.
    /// </summary>
    public static class ColourWheel
    {
        /// <summary>The picture of the wheel is this many pixels each way.</summary>
        public const int Size = 256;

        /// <summary>The strips on the bars are this many pixels long and one high.</summary>
        public const int StripLength = 64;

        // Pixels of clear border round the disc, so that its soft edge is never cut
        private const float Border = 1.5f;

        /// <summary>The disc's radius as a share of its picture's side.</summary>
        public const float RadiusShare = 0.5f - Border / Size;

        // One press of a key or the stick, and one step of a held one
        private const float HueStep = 1f, HueStepHeld = 4f;
        private const float ShareStep = 0.01f, ShareStepHeld = 0.03f;

        // A piece's first colour is often near black, where a hue does not show: the first one the
        // player points at is made at least this bright and strong
        private const float DarkBelow = 0.45f, FirstBright = 0.85f;
        private const float GreyBelow = 0.25f, FirstStrong = 0.8f;

        #region Colours

        /// <summary>The colour as 0xRRGGBB.</summary>
        public static uint ToRgb(Hsv c)
        {
            float h = Wrap(c.H) / 60f, s = Clamp01(c.S), v = Clamp01(c.V);
            int sector = (int)h % 6;
            float f = h - (int)h;
            float p = v * (1f - s), q = v * (1f - s * f), t = v * (1f - s * (1f - f));
            switch (sector)
            {
                case 0: return Pack(v, t, p);
                case 1: return Pack(q, v, p);
                case 2: return Pack(p, v, t);
                case 3: return Pack(p, q, v);
                case 4: return Pack(t, p, v);
                default: return Pack(v, p, q);
            }
        }

        /// <summary>The Hsv of 0xRRGGBB. A grey has no hue and says 0.</summary>
        public static Hsv FromRgb(uint rgb)
        {
            float r = ((rgb >> 16) & 255) / 255f, g = ((rgb >> 8) & 255) / 255f, b = (rgb & 255) / 255f;
            float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            float span = max - min;
            if (span <= 0f) return new Hsv(0f, 0f, max);

            float h;
            if (max == r) h = (g - b) / span;
            else if (max == g) h = 2f + (b - r) / span;
            else h = 4f + (r - g) / span;
            return new Hsv(Wrap(h * 60f), span / max, max);
        }

        /// <summary>
        /// Where a colour set from outside leaves the page's own: the hue it had while the new colour is
        /// a grey, and the strength while it is black, neither of which the new colour can say.
        /// </summary>
        public static Hsv Keep(Hsv was, uint rgb)
        {
            Hsv now = FromRgb(rgb);
            if (now.V <= 0f) return new Hsv(was.H, was.S, 0f);
            if (now.S <= 0f) now.H = was.H;
            return now;
        }

        #endregion

        #region The wheel

        /// <summary>
        /// The hue and strength at a point of the wheel, from its middle in shares of its radius, y up.
        /// Outside the rim is the rim: a finger that slides off keeps turning the hue.
        /// </summary>
        public static Hsv Pick(float x, float y, float brightness)
        {
            float r = (float)Math.Sqrt(x * x + y * y);
            float h = r > 0f ? Wrap((float)(Math.Atan2(y, x) * 180.0 / Math.PI)) : 0f;
            return new Hsv(h, Math.Min(1f, r), brightness);
        }

        /// <summary>Where a colour is on the wheel, in the same measure.</summary>
        public static void Place(Hsv c, out float x, out float y)
        {
            double a = Wrap(c.H) * Math.PI / 180.0;
            float s = Clamp01(c.S);
            x = (float)Math.Cos(a) * s;
            y = (float)Math.Sin(a) * s;
        }

        /// <summary>The wheel's picture at full brightness: Size x Size of R, G, B, A, bottom row first, clear outside the disc.</summary>
        public static byte[] Render()
        {
            var pixels = new byte[Size * Size * 4];
            const float Middle = (Size - 1) * 0.5f;
            const float Radius = RadiusShare * Size;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = x - Middle, dy = y - Middle;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                float cover = Clamp01(Radius - r + 0.5f);
                if (cover <= 0f) continue;

                Write(pixels, (y * Size + x) * 4, ToRgb(Pick(dx / Radius, dy / Radius, 1f)), cover);
            }
            return pixels;
        }

        /// <summary>
        /// How bright the wheel itself is drawn for a brightness: it darkens with it, but never so far
        /// that its colours cannot be told apart.
        /// </summary>
        public static float Shown(float brightness) => 0.4f + 0.6f * Clamp01(brightness);

        #endregion

        #region The bars

        /// <summary>What the hue bar shows: every hue, left to right. Four bytes for each of StripLength pixels.</summary>
        public static void HueStrip(byte[] into)
        {
            // The last hue is the first again, so the strip stops one pixel short of it
            for (int i = 0; i < StripLength; i++) Write(into, i * 4, ToRgb(new Hsv(360f * i / StripLength, 1f, 1f)), 1f);
        }

        /// <summary>The strength bar: the colour from grey to full, as bright as it is.</summary>
        public static void StrengthStrip(Hsv c, byte[] into)
        {
            float bright = Math.Max(c.V, 0.35f);
            for (int i = 0; i < StripLength; i++) Write(into, i * 4, ToRgb(new Hsv(c.H, i / (StripLength - 1f), bright)), 1f);
        }

        /// <summary>The brightness bar: the colour from black to full.</summary>
        public static void BrightnessStrip(Hsv c, byte[] into)
        {
            for (int i = 0; i < StripLength; i++) Write(into, i * 4, ToRgb(new Hsv(c.H, c.S, i / (StripLength - 1f))), 1f);
        }

        #endregion

        #region Steps

        /// <summary>One step round the ring of hues, which has no end; held keys take bigger ones.</summary>
        public static float StepHue(float h, int direction, bool held)
        {
            return Wrap((float)Math.Round(h) + direction * (held ? HueStepHeld : HueStep));
        }

        /// <summary>One step of the strength or the brightness, in whole hundredths, stopping at the ends.</summary>
        public static float StepShare(float share, int direction, bool held)
        {
            float next = (float)Math.Round(share * 100f) / 100f + direction * (held ? ShareStepHeld : ShareStep);
            return Clamp01((float)Math.Round(next * 100f) / 100f);
        }

        /// <summary>
        /// The first colour a player points at, for a piece that still has the colour it came with. That
        /// is often near black or grey, where another hue looks like no change at all, so the new one is
        /// lifted to where it shows. After that nothing is lifted: he may want it dark.
        /// </summary>
        public static Hsv LiftFirst(Hsv c, bool strengthToo)
        {
            if (c.V < DarkBelow) c.V = FirstBright;
            if (strengthToo && c.S < GreyBelow) c.S = FirstStrong;
            return c;
        }

        #endregion

        #region Words

        /// <summary>"#D8432E".</summary>
        public static string Hex(uint rgb) => "#" + (rgb & 0xFFFFFF).ToString("X6");

        /// <summary>
        /// What the colour is called, in capitals and at most ten letters: "RED", "DARK GREEN". For the rows,
        /// where a number would say nothing.
        /// </summary>
        public static string Name(uint rgb)
        {
            Hsv c = FromRgb(rgb);
            if (c.V < 0.13f) return "BLACK";
            if (c.S < 0.1f || c.S * c.V < 0.07f)
            {
                if (c.V > 0.9f) return "WHITE";
                return c.V < 0.4f ? "DARK GREY" : c.V > 0.7f ? "PALE GREY" : "GREY";
            }

            // Orange and yellow gone dark or dull have names of their own
            if (c.H >= 14f && c.H < 48f)
            {
                if (c.V < 0.35f) return "DARK BROWN";
                if (c.V < 0.62f) return "BROWN";
                if (c.S < 0.42f) return c.V > 0.88f && c.S < 0.22f ? "CREAM" : "TAN";
            }
            if (c.H >= 48f && c.H < 70f && c.V < 0.62f) return "OLIVE";

            string hue = Hue(c.H);
            if (c.V < 0.45f) return hue == "PURPLE" ? "PLUM" : hue == "ORANGE" ? "DARK BROWN" : hue == "YELLOW" ? "OLIVE" : "DARK " + hue;
            if (c.S < 0.35f) return hue == "PURPLE" ? "LILAC" : hue == "ORANGE" ? "PEACH" : hue == "YELLOW" ? "CREAM" : "PALE " + hue;
            return hue;
        }

        private static string Hue(float h)
        {
            if (h < 14f) return "RED";
            if (h < 40f) return "ORANGE";
            if (h < 66f) return "YELLOW";
            if (h < 92f) return "LIME";
            if (h < 155f) return "GREEN";
            if (h < 176f) return "MINT";
            if (h < 200f) return "CYAN";
            if (h < 256f) return "BLUE";
            if (h < 290f) return "PURPLE";
            if (h < 345f) return "PINK";
            return "RED";
        }

        #endregion

        private static float Wrap(float degrees)
        {
            degrees %= 360f;
            return degrees < 0f ? degrees + 360f : degrees;
        }

        private static float Clamp01(float v) => v > 0f ? (v < 1f ? v : 1f) : 0f;

        private static uint Pack(float r, float g, float b)
        {
            return (uint)(r * 255f + 0.5f) << 16 | (uint)(g * 255f + 0.5f) << 8 | (uint)(b * 255f + 0.5f);
        }

        private static void Write(byte[] to, int at, uint rgb, float alpha)
        {
            to[at] = (byte)(rgb >> 16);
            to[at + 1] = (byte)(rgb >> 8);
            to[at + 2] = (byte)rgb;
            to[at + 3] = (byte)(alpha * 255f + 0.5f);
        }
    }
}
