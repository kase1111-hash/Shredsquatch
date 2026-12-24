using System;
using Shredsquatch.Core;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The goggles the player can pick, on the Head socket, over a face with eyes in it (RiderGearArt). Each
    /// covers those eyes, stays under the line of a hat's brim so that any hat comes down over it, and has
    /// its strap or its arms run back to where a hat or the hair hides them.
    /// </summary>
    public static partial class GoggleArt
    {
        /// <summary>The parts by name: the frame with the strap, and the glass.</summary>
        public const string FramePart = "GoggleFrame", LensPart = "GoggleLens";

        /// <summary>Most triangles a pair may have.</summary>
        public const int TriangleBudget = 320;

        private const float Crease = 70f;

        /// <summary>The pair. OutfitsOwn and None are none of them: an empty model.</summary>
        public static ArtModel Build(GoggleStyle style)
        {
            var b = new ModelBuilder("Goggles" + style);
            switch (style)
            {
                case GoggleStyle.Classic: Classic(b); break;
                case GoggleStyle.Wide: Wide(b); break;
                case GoggleStyle.Retro: Retro(b); break;
                case GoggleStyle.Visor: Visor(b); break;
                case GoggleStyle.Shades: Shades(b); break;
            }
            return b.Build();
        }

        // The colours they have where GearLook's materials are not worn: its defaults
        private static void Frame(ModelBuilder b) => b.Paint(FramePart, new ArtColor(0.125f, 0.141f, 0.173f), 0.35f).Soft(Crease);

        private static void Lens(ModelBuilder b) => b.Paint(LensPart, new ArtColor(1f, 0.541f, 0.118f), 0.85f, 0.3f).Soft(Crease);

        // The strap on both sides from so many degrees off the nose to past the ear, and up under the hat there
        private static void Strap(ModelBuilder b, float from, float low, float high)
        {
            const float To = 146f, Ear = 98f, Rise = 0.024f, Proud = 0.0055f;
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                RiderGearArt.Patch(b, 7, 1, (s, t) =>
                {
                    float azimuth = Mix(from, To, k > 0 ? s : 1f - s), past = MathF.Max(0f, (azimuth - Ear) / (To - Ear));
                    return RiderGearArt.OnHead(k * azimuth, Mix(low, high, t) + Rise * past * (0.4f + 0.6f * past), Proud);
                });
            }
        }

        // One wide lens in a fat frame, a buckle on either side
        private static void Classic(ModelBuilder b)
        {
            Frame(b);
            RiderGearArt.Patch(b, 14, 4, (s, t) => ClassicAt(s, t, 0f, 0.029f, 0.3f));
            Strap(b, 66f, -0.015f, 0.012f);
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                RiderGearArt.Patch(b, 3, 2, (s, t) =>
                    RiderGearArt.OnHead(k * 74f + (s - 0.5f) * 13f, Mix(-0.018f, 0.014f, t), 0.003f + 0.01f * Puff(s, 0.34f) * Puff(t, 0.5f)));
            }

            Lens(b);
            RiderGearArt.Patch(b, 12, 4, (s, t) => ClassicAt(s, t, 0.0072f, 0.0345f, 0.42f));
        }

        private static Vec3 ClassicAt(float s, float t, float inset, float proud, float edge)
        {
            return Across(s, t, new Outline(72f - inset * 900f, 0.036f - inset, 0.018f - inset, -0.034f + inset, -0.022f + inset, 0.016f), -0.002f, proud, edge);
        }

        // All lens from cheek to cheek: bent both ways, as a big one is, with only the foam behind it to be seen
        private static void Wide(ModelBuilder b)
        {
            Frame(b);
            RiderGearArt.Patch(b, 14, 3, (s, t) => WideAt(s, t, 0f, 0.021f, 0.34f));
            Strap(b, 68f, -0.018f, 0.014f);
            Lens(b);
            RiderGearArt.Patch(b, 14, 6, (s, t) => WideAt(s, t, 0.0035f, 0.041f, 0.5f));
        }

        private static Vec3 WideAt(float s, float t, float inset, float proud, float edge)
        {
            return Across(s, t, new Outline(78f - inset * 460f, 0.036f - inset, 0.022f - inset, -0.045f + inset, -0.033f + inset, 0.022f), -0.006f, proud, edge);
        }

        // What a lens reaches to: so many degrees to either side, how high and how low in the middle and at
        // the temples, and how far the notch over the nose goes up
        private readonly struct Outline
        {
            public readonly float Half, Top, TopEnd, Bottom, BottomEnd, Notch;

            public Outline(float half, float top, float topEnd, float bottom, float bottomEnd, float notch)
            {
                Half = half;
                Top = top;
                TopEnd = topEnd;
                Bottom = bottom;
                BottomEnd = bottomEnd;
                Notch = notch;
            }
        }

        // A cushion inside an outline, bent round the face: proud in the middle, edge how much of its height
        // its round rim takes, middle the height that its corners are rounded towards
        private static Vec3 Across(float s, float t, in Outline line, float middle, float proud, float edge)
        {
            // Closer together towards the edges, so that its corners are round and it curls in smoothly
            float side = MathF.Sin((s - 0.5f) * MathF.PI), up = 0.5f + 0.5f * MathF.Sin((t - 0.5f) * MathF.PI);
            float away = side * side, end = MathF.Sqrt(MathF.Max(0f, 1f - away * away * away));
            float top = Mix(line.Top, line.TopEnd, away), bottom = Mix(line.Bottom, line.BottomEnd, away) + line.Notch * MathF.Exp(-away * 26f);
            float y = middle + (Mix(bottom, top, up) - middle) * (0.35f + 0.65f * end);
            return RiderGearArt.OnHead(side * line.Half, y, Mix(0.002f, proud, Puff(up, edge) * MathF.Max(0.04f, end)));
        }

        // Two round lenses, each in a thick ring, a bridge between them
        private static void Retro(ModelBuilder b)
        {
            const int Round = 14;
            const float Out = 21.5f;                                        // degrees off the nose
            float[] radii = { 0.0365f, 0.0355f, 0.0275f, 0.026f }, prouds = { 0.001f, 0.019f, 0.0215f, 0.0155f };
            for (int side = -1; side <= 1; side += 2)
            {
                float middle = side * Out;
                Frame(b);
                RiderGearArt.Patch(b, Round, 3, (s, t) => Disc(middle, s, radii[(int)MathF.Round((1f - t) * 3f)], prouds[(int)MathF.Round((1f - t) * 3f)]));
                Lens(b);
                RiderGearArt.Patch(b, Round, 2, (s, t) => Disc(middle, s, 0.0265f * t, 0.0165f + 0.0055f * (1f - t * t)));
            }
            Frame(b);
            RiderGearArt.Patch(b, 2, 2, (s, t) => RiderGearArt.OnHead((s - 0.5f) * 16f, Mix(0.002f, 0.014f, t), 0.006f + 0.011f * Puff(t, 0.5f)));
            Strap(b, 37f, -0.0085f, 0.0085f);
        }

        // A point of a round thing on the head: s is how far round, clockwise as he has it
        private static Vec3 Disc(float middle, float s, float radius, float proud)
        {
            float angle = -MathF.PI * 2f * s, y = 0.0015f + MathF.Cos(angle) * radius;
            // As far aside as it would be on a flat plate, so that it stays round where the head curves away
            return RiderGearArt.OnHead(middle + MathF.Asin(Math.Clamp(MathF.Sin(angle) * radius / RiderProportions.HeadRadius, -1f, 1f)) * 180f / MathF.PI, y, proud);
        }

        // A slim band of glass with a ridge along it, straight across and round to the temples, under a bar
        private static void Visor(ModelBuilder b)
        {
            Lens(b);
            RiderGearArt.Patch(b, 16, 4, (s, t) => VisorAt(s, Mix(0.02f, 0.82f, t), t < 0.1f || t > 0.9f ? 0.015f : t > 0.4f && t < 0.6f ? 0.0285f : 0.0225f));
            Frame(b);
            RiderGearArt.Patch(b, 16, 2, (s, t) => VisorAt(s, Mix(0.72f, 1.02f, t), t < 0.1f ? 0.012f : t > 0.9f ? 0.002f : 0.0265f));
            RiderGearArt.Patch(b, 16, 2, (s, t) => VisorAt(s, Mix(-0.14f, 0.1f, t), t < 0.1f ? 0.002f : t > 0.9f ? 0.012f : 0.0225f));
            Strap(b, 78f, -0.004f, 0.017f);
        }

        private static Vec3 VisorAt(float s, float t, float proud)
        {
            float side = MathF.Sin((s - 0.5f) * MathF.PI), away = side * side, end = away * away * away;
            float y = Mix(-0.017f + 0.014f * MathF.Exp(-away * 30f), 0.028f, t) - 0.002f * away;
            y = Mix(y, 0.0065f, 0.45f * end);
            return RiderGearArt.OnHead(side * 84f, y, Mix(0.002f, proud, 1f - end * 0.8f));
        }

        // Sunglasses: a heavy brow over two lenses, arms back to the ears and no strap
        private static void Shades(ModelBuilder b)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side;
                Frame(b);
                RiderGearArt.Patch(b, 6, 4, (s, t) => ShadeAt(k, s, t, 0f, 0.016f, 0.2f));
                // The arm, thick enough to be seen from above, its end going down behind the ear
                RiderGearArt.Patch(b, 6, 2, (s, t) =>
                {
                    float back = k > 0 ? s : 1f - s, drop = MathF.Max(0f, back - 0.75f) * 0.07f;
                    float off = 0.004f + 0.007f * MathF.Max(0f, 1f - back * 3f);
                    return RiderGearArt.OnHead(k * Mix(37f, 112f, back), Mix(0.0085f, 0.0215f, t) - drop, t > 0.4f && t < 0.6f ? off + 0.0045f : off);
                });
                Lens(b);
                RiderGearArt.Patch(b, 6, 4, (s, t) => ShadeAt(k, s, t, 0.0055f, 0.0195f, 0.34f));
            }
            Frame(b);
            RiderGearArt.Patch(b, 2, 2, (s, t) => RiderGearArt.OnHead((s - 0.5f) * 17f, Mix(0.007f, 0.0185f, t), 0.005f + 0.0095f * Puff(t, 0.5f)));
        }

        // One side of the front: square above, rounded and narrower below, its outer corner turned up
        private static Vec3 ShadeAt(int side, float s, float t, float inset, float proud, float edge)
        {
            float outward = side > 0 ? s : 1f - s;                          // 0 by the nose
            float across = 0.5f + 0.5f * MathF.Sin((outward - 0.5f) * MathF.PI), up = 0.5f + 0.5f * MathF.Sin((t - 0.5f) * MathF.PI);
            float x = across * 2f - 1f, round = MathF.Sqrt(MathF.Max(0f, 1f - MathF.Pow(MathF.Abs(x), 5f)));
            float top = 0.027f + 0.004f * x * MathF.Max(0f, x) - inset * 0.8f, bottom = -0.0225f + inset * 0.8f;
            float y = Mix(0.007f, Mix(bottom, top, up), t < 0.5f ? round : 0.55f + 0.45f * round);
            float narrow = 1f - 0.12f * (1f - up), azimuth = 22.5f + x * (17.5f - inset * 330f) * narrow;
            return RiderGearArt.OnHead(side * azimuth, y, Mix(0.002f, proud, MathF.Min(Puff(up, edge), Puff(across, edge * 0.8f))));
        }

        // 0 at both ends of 0-1, 1 in between: a soft edge
        private static float Puff(float t, float edge) => RiderGearArt.Cushion(t, edge);

        private static float Mix(float a, float b, float t) => RiderGearArt.Blend(a, b, t);
    }
}
