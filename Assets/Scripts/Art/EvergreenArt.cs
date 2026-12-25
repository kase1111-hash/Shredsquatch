using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Two evergreens one knows at sight, drawn light for the forest beside the runs (ForestArt) and with more
    /// boughs for the ones that stand singly (ArtLibrary):
    ///
    /// Blue spruce: a dense cone down to the snow. Each tier is a star of stiff boughs, silver at their tips and
    /// dark blue green where they go in under the next tier, some of them with a load of snow.
    ///
    /// Ponderosa: a tall straight trunk of orange plated bark, bare for the lower half, a dead stub or two, and
    /// high up a few round tufts of long needles that stand apart, each with a cap of snow.
    ///
    /// The needles take their colours from NeedleColours, so the part they are in is marked as such.
    /// </summary>
    public static class EvergreenArt
    {
        /// <summary>A ponderosa's bark. Its plates are the bark texture's.</summary>
        public static readonly ArtColor OrangeBark = new ArtColor(0.70f, 0.39f, 0.20f);

        private static readonly ArtColor Bark = new ArtColor(0.34f, 0.24f, 0.16f);
        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);

        /// <summary>What the parts of the model being drawn are called.</summary>
        public struct Parts
        {
            public string Bark, Needles, Snow;
            public float SnowSmoothness;

            /// <summary>The trunk goes this far below the foot of the tree (m).</summary>
            public float Foot;
        }

        /// <summary>
        /// A blue spruce height tall whose lowest boughs reach spread out. boughs: how many each tier has, from the
        /// ground up; loads: on how many of a tier's boughs snow lies.
        /// </summary>
        public static void BlueSpruce(ModelBuilder b, ref ArtRandom random, in Parts parts, NeedleTone tone, float height, float spread,
            int[] boughs, int[] loads)
        {
            float low = height * 0.035f;
            b.Paint(parts.Bark, Bark).Texture(ArtTexture.Bark)
                .Tube(new Vec3(0f, -parts.Foot, 0f), new Vec3(0f, height * 0.12f, 0f), 0.22f, 0.18f, 3, false, false);

            int tiers = boughs.Length;
            // The tiers stand closer the higher they are, as they are smaller
            float total = 0f;
            for (int i = 0; i < tiers; i++) total += Rise(i, tiers);
            float y = low, turn = random.Range(0f, 360f);
            for (int i = 0; i < tiers; i++)
            {
                bool last = i == tiers - 1;
                float up = (height - low) * Rise(i, tiers) / total;
                float radius = spread * (1f - (y - low) / (height - low)) * random.Range(0.96f, 1.05f) + 0.04f;
                // Past the foot of the next tier, which hides the point
                float point = last ? up : up * 2.05f;
                Star(b, parts, tone, y, radius, point, boughs[i], turn, loads[i], last);
                y += up;
                turn += 180f / boughs[i] + random.Range(-9f, 9f);
            }
        }

        private static float Rise(int tier, int tiers) => tier == tiers - 1 ? 1.25f : 1f - 0.42f * tier / tiers;

        // One tier: boughs that stick out of it like the points of a star, a flat dark floor between them, and the snow
        private static void Star(ModelBuilder b, in Parts parts, NeedleTone tone, float y, float radius, float point, int boughs, float turn,
            int loads, bool last)
        {
            float step = 2f * MathF.PI / boughs, from = turn * (MathF.PI / 180f);
            var top = new Vec3(0f, y + point, 0f);
            float valley = last ? 0.72f : 0.66f, lift = 0.17f * radius;
            Vec3 Tip(int k) => new Vec3(MathF.Sin(from + k * step) * radius, y, MathF.Cos(from + k * step) * radius);
            Vec3 Between(int k) => new Vec3(MathF.Sin(from + (k + 0.5f) * step) * radius * valley, y + lift,
                MathF.Cos(from + (k + 0.5f) * step) * radius * valley);

            Vec2 tip = NeedleColours.At(tone, 0f), notch = NeedleColours.At(tone, 0.62f), deep = NeedleColours.At(tone, 1f);
            Needles(b, parts, deep);
            for (int k = 0; k < boughs; k++)
            {
                Vec3 at = Tip(k), left = Between(k - 1), right = Between(k);
                b.Triangle(at, left, top, at + left, tip, notch, deep);
                b.Triangle(at, top, right, at + right, tip, deep, notch);
            }
            var down = new Vec3(0f, -1f, 0f);
            for (int k = 1; k < boughs - 1; k++) b.Triangle(Between(0), Between(k), Between(k + 1), down);

            if (loads <= 0 && !last) return;
            b.Paint(parts.Snow, Snow, parts.SnowSmoothness);
            for (int n = 0; n < loads; n++)
            {
                // A kite over the ridge of a bough: from near its tip to half way in, a little down either side
                int k = n * boughs / loads;
                Vec3 at = Tip(k), left = Between(k - 1), right = Between(k);
                var out3 = new Vec3(at.X, 0f, at.Z);
                Vec3 proud = out3.Normalized() * 0.03f + new Vec3(0f, 0.045f, 0f);
                Vec3 near = Vec3.Lerp(at, top, 0.10f) + proud, far = Vec3.Lerp(at, top, 0.52f) + proud;
                Vec3 mid = Vec3.Lerp(at, top, 0.24f);
                Vec3 l = Vec3.Lerp(mid, left, 0.62f) + proud, r = Vec3.Lerp(mid, right, 0.62f) + proud;
                b.Triangle(near, l, far, at + left + Vec3.Up);
                b.Triangle(near, far, r, at + right + Vec3.Up);
            }
        }

        /// <summary>
        /// A ponderosa height tall whose tufts reach spread out. tufts: how many stand round the trunk out of the
        /// middle of the crown; sides: how round they are; stubs: dead branches on the bare trunk.
        /// </summary>
        public static void Ponderosa(ModelBuilder b, ref ArtRandom random, in Parts parts, float height, float spread, int trunkSides, float thick,
            int tufts, int sides, int stubs)
        {
            b.Paint(parts.Bark, OrangeBark).Texture(ArtTexture.Bark)
                .Tube(new Vec3(0f, -parts.Foot, 0f), new Vec3(0f, height * 0.90f, 0f), thick, thick * 0.42f, trunkSides, false, false);

            float turn = random.Range(0f, 360f);
            for (int i = 0; i < stubs; i++)
            {
                float a = (turn + 200f + 137.5f * i) * (MathF.PI / 180f), y = height * (0.40f - 0.07f * i);
                b.Tube(new Vec3(0f, y, 0f), new Vec3(MathF.Sin(a) * 1.4f, y + 0.4f, MathF.Cos(a) * 1.4f), 0.12f, 0f, 3, false, false);
            }

            // The one on top is the tall middle of the crown; the others stand out of it round the trunk, one well
            // across from the next, smaller and closer in the higher they are
            float heart = height * Heart;
            Tuft(b, ref random, parts, new Vec3(0f, heart, 0f), spread * 0.55f, height - heart, 0.64f, 0.60f, sides);
            for (int i = 0; i < tufts; i++)
            {
                float t = tufts > 1 ? (float)i / (tufts - 1) : 0f;
                float size = spread * (0.52f - 0.10f * t) * random.Range(0.94f, 1.06f);
                float off = (spread * 0.98f - size * 1.08f) * (1f - 0.22f * t);
                float a = (turn + 137.5f * i + random.Range(-14f, 14f)) * (MathF.PI / 180f);
                float y = height * (CrownLow + (CrownHigh - CrownLow) * t);
                Tuft(b, ref random, parts, new Vec3(MathF.Sin(a) * off, y, MathF.Cos(a) * off), size, size * 0.80f, 0.58f, 0.70f, sides);
            }
        }

        // The middles of the crown's heart, and of a ponderosa's lowest and highest tufts round it, as shares of its height
        private const float Heart = 0.825f, CrownLow = 0.56f, CrownHigh = 0.80f;

        // A round tuft of needles about middle: a dark bowl below, its widest at the middle, drawn in to a shoulder
        // shoulderAt of the way up to its top, and snow on that. No two of its sides reach out as far
        private static void Tuft(ModelBuilder b, ref ArtRandom random, in Parts parts, Vec3 middle, float size, float up, float shoulderAt, float drawnIn, int sides)
        {
            float turn = random.Range(0f, 2f * MathF.PI), step = 2f * MathF.PI / sides, shoulder = up * shoulderAt;
            var wide = new Vec3[sides];
            var high = new Vec3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = turn + k * step + random.Range(-0.16f, 0.16f), r = size * random.Range(0.90f, 1.08f);
                var way = new Vec3(MathF.Sin(a), 0f, MathF.Cos(a));
                wide[k] = middle + way * r + new Vec3(0f, size * random.Range(-0.14f, 0.06f), 0f);
                high[k] = middle + way * (r * drawnIn) + new Vec3(0f, shoulder * random.Range(0.92f, 1.08f), 0f);
            }
            Vec2 lit = NeedleColours.At(NeedleTone.Ponderosa, 0f), side = NeedleColours.At(NeedleTone.Ponderosa, 0.55f),
                dark = NeedleColours.At(NeedleTone.Ponderosa, 1f);
            Vec3 bottom = middle + new Vec3(0f, -0.62f * size, 0f), top = middle + new Vec3(0f, up, 0f);

            Needles(b, parts, side);
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                Vec3 face = wide[k] + wide[n] - middle * 2f;
                b.Triangle(bottom, wide[k], wide[n], face + new Vec3(0f, -size, 0f), dark, side, side);
                b.Triangle(wide[k], high[k], high[n], face, side, lit, lit);
                b.Triangle(wide[k], high[n], wide[n], face, side, lit, side);
            }
            b.Paint(parts.Snow, Snow, parts.SnowSmoothness);
            for (int k = 0; k < sides; k++) b.Triangle(top, high[k], high[(k + 1) % sides], Vec3.Up);
        }

        private static void Needles(ModelBuilder b, in Parts parts, Vec2 spot)
        {
            b.Paint(parts.Needles, NeedleColours.Of(NeedleTone.Pine), NeedleColours.Smoothness).Needles().Spot(spot);
        }
    }
}
