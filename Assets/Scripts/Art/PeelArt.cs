using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A peel lying open on the snow: the stem sticks up where it was opened, and four flaps arch away from
    /// it and curl at the tips, one of them flopped over with its pale inside up. A good deal bigger than a
    /// real one, or nobody would see it coming at speed. In metres, standing on y = 0.
    /// </summary>
    public static class PeelArt
    {
        /// <summary>From the stem to the tip of the longest flap.</summary>
        public const float Reach = 0.46f;

        /// <summary>The top of the stem.</summary>
        public const float Height = 0.24f;

        /// <summary>Most triangles it may cost.</summary>
        public const int Budget = 160;

        public const string SkinPart = "Skin";
        public const string InsidePart = "Inside";
        public const string TipPart = "Tip";

        private static readonly ArtColor Skin = new ArtColor(0.98f, 0.77f, 0.10f);
        private static readonly ArtColor SkinGlow = new ArtColor(0.13f, 0.09f, 0.01f);
        private static readonly ArtColor Inside = new ArtColor(0.95f, 0.88f, 0.66f);
        private static readonly ArtColor InsideGlow = new ArtColor(0.09f, 0.08f, 0.05f);
        private static readonly ArtColor Brown = new ArtColor(0.27f, 0.19f, 0.10f);

        private const float Thick = 0.016f;     // the skin's
        private const float CrownHeight = 0.13f, CrownOut = 0.035f;

        // A flap from the crown out: how far (share of its reach), how high and how wide (half) at each cut.
        // The last cut is the tip, where it runs to a point
        private static readonly float[] Out = { 0f, 0.26f, 0.58f, 0.84f, 1f };
        private static readonly float[] HalfWide = { 0.034f, 0.078f, 0.088f, 0.055f, 0f };
        private static readonly float[] Arched = { CrownHeight, 0.145f, 0.05f, 0.02f, 0.075f };

        // Flopped over: up and then back down on its other side, the inside to the sky
        private static readonly float[] Flopped = { CrownHeight, 0.075f, 0.03f, 0.028f, 0.045f };

        public static ArtModel Build()
        {
            var b = new ModelBuilder("FourFlaps");

            b.Paint(SkinPart, Skin, SkinGlow, 0.35f);
            b.Tube(new Vec3(0f, CrownHeight - 0.02f, 0f), new Vec3(0.012f, 0.195f, 0.006f), 0.046f, 0.02f, 5, false, false);
            b.Paint(TipPart, Brown, 0.2f);
            b.Tube(new Vec3(0.012f, 0.195f, 0.006f), new Vec3(0.02f, Height, 0.01f), 0.02f, 0.017f, 5, false, true);

            // Four flaps, none quite like the next: it was dropped, not laid out
            Flap(b, 14f, 1f, Arched, false);
            Flap(b, 109f, 0.88f, Arched, false);
            Flap(b, 193f, 0.96f, Arched, false);
            Flap(b, 281f, 0.9f, Flopped, true);

            return b.Build();
        }

        // One flap along +Z before the turn. Its skin is on top (over: underneath), the middle stands a little
        // higher than the edges, and the inside lies Thick under it
        private static void Flap(ModelBuilder b, float yaw, float length, float[] height, bool over)
        {
            b.Push().RotateY(yaw);
            Side(b, over ? InsidePart : SkinPart, length, height, 0f, Vec3.Up);
            Side(b, over ? SkinPart : InsidePart, length, height, -Thick, new Vec3(0f, -1f, 0f));
            b.Pop();
        }

        private static void Side(ModelBuilder b, string part, float length, float[] height, float lift, Vec3 outward)
        {
            if (part == SkinPart) b.Paint(SkinPart, Skin, SkinGlow, 0.35f);
            else b.Paint(InsidePart, Inside, InsideGlow, 0.15f);

            for (int i = 0; i + 1 < Out.Length; i++)
            {
                Cut(length, height, lift, i, out Vec3 left, out Vec3 middle, out Vec3 right);
                Cut(length, height, lift, i + 1, out Vec3 nextLeft, out Vec3 nextMiddle, out Vec3 nextRight);
                b.Triangle(left, middle, nextMiddle, outward);
                b.Triangle(middle, right, nextMiddle, outward);
                if (HalfWide[i + 1] <= 0f) continue;
                b.Triangle(left, nextLeft, nextMiddle, outward);
                b.Triangle(right, nextRight, nextMiddle, outward);
            }
        }

        // The underside shares the skin's edges, so the flap is closed all round
        private static void Cut(float length, float[] height, float lift, int i, out Vec3 left, out Vec3 middle, out Vec3 right)
        {
            float z = CrownOut + (Reach - CrownOut) * length * Out[i];
            float y = height[i];
            float half = HalfWide[i];
            float edge = Math.Max(0.006f, y - half * 0.42f);
            left = new Vec3(-half, edge, z);
            right = new Vec3(half, edge, z);
            middle = new Vec3(0f, Math.Max(edge, y) + (half > 0f ? lift : 0f), z);
        }
    }
}
