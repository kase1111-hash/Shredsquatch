using System;

namespace Shredsquatch.UI
{
    /// <summary>
    /// The shapes the in-run HUD is made of: the plate under its texts and the thin line round it, the bars' round
    /// ends, and its few small pictures (the coin, the medal, the turning arrow, the Sasquatch's head and the rider
    /// it is after).
    /// </summary>
    public static partial class ToySprites
    {
        /// <summary>A HUD panel's plate, its corners softened, and the line round it, brighter where the light falls.</summary>
        public const string HudPlate = "hudPlate";
        public const string HudRim = "hudRim";

        /// <summary>A bar: round at both ends, lit along its upper half; and the same round at one end only.</summary>
        public const string Pill = "pill";
        public const string PillLeft = "pillLeft";
        public const string PillRight = "pillRight";

        public const string Coin = "coin";
        public const string Medal = "medal";
        /// <summary>An arrow going round: a trick.</summary>
        public const string Spin = "spin";
        /// <summary>The Sasquatch's head, in its own colours: leave its Image white to show them.</summary>
        public const string SquatchHead = "squatchHead";
        /// <summary>...and the avalanche's in its place: a breaking wall of snow.</summary>
        public const string AvalancheHead = "avalancheHead";
        public const string RiderMark = "riderMark";

        /// <summary>The plate's corners, and how much of its picture they take: less than half of the lowest panel.</summary>
        public const float HudRadius = 9f;
        public const int HudBorder = 14;

        /// <summary>
        /// The pill's ends in pixels. An Image that shows it wants its pixels-per-unit multiplier at this over half
        /// the bar's height, for ends that are half circles (UiFactory).
        /// </summary>
        public const int PillBorder = 15;

        private static SpriteImage RenderHud(string name)
        {
            switch (name)
            {
                case HudPlate: return Plate(name);
                case HudRim: return PlateLine(name, 1.7f);
                case Pill: return RoundEnds(name, true, true);
                case PillLeft: return RoundEnds(name, true, false);
                case PillRight: return RoundEnds(name, false, true);
                case Coin: return CoinFace(name);
                case Medal: return MedalFace(name);
                case Spin: return TurningArrow(name);
                case SquatchHead: return Head(name);
                case AvalancheHead: return SnowFront(name);
                case RiderMark: return Rider(name);
                default: return null;
            }
        }

        private static SpriteImage Plate(string name)
        {
            return RoundedBox(name, 64, HudRadius, HudBorder);
        }

        private static SpriteImage PlateLine(string name, float wide)
        {
            const int size = 64;
            var image = new SpriteImage(name, size, size, HudBorder, false);
            const float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                // From above: the upper edge is the bright one
                float light = 0.42f + 0.58f * Clamp01((y + 0.5f) / size);
                for (int x = 0; x < size; x++)
                {
                    float d = RoundedBoxDistance(x + 0.5f - half, y + 0.5f - half, half, half, HudRadius);
                    image.Set(x, y, 1f, Coverage(d) * Clamp01(d + wide + 0.5f) * light);
                }
            }
            return image;
        }

        private static SpriteImage RoundEnds(string name, bool left, bool right)
        {
            const int size = 32;
            var image = new SpriteImage(name, size, size, PillBorder, false);
            const float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float up = (y + 0.5f) / size;
                float white = 0.80f + 0.20f * Clamp01((up - 0.30f) / 0.35f);
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f - half, py = y + 0.5f - half;
                    bool round = px < 0f ? left : right;
                    float d = round ? RoundedBoxDistance(px, py, half, half, half - 1f) : Math.Abs(py) - half;
                    image.Set(x, y, white, Coverage(d));
                }
            }
            return image;
        }

        /// <summary>One flat shape laid over what is there, from its signed distance.</summary>
        private static void Lay(SpriteImage image, Func<float, float, float> distance, float r, float g, float b, float alpha = 1f)
        {
            float cx = image.Width * 0.5f, cy = image.Height * 0.5f;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    float over = Coverage(distance(x + 0.5f - cx, y + 0.5f - cy)) * alpha;
                    if (over > 0f) image.Over(x, y, r, g, b, over);
                }
            }
        }

        private static void Lay(SpriteImage image, Func<float, float, float> distance, float white, float alpha = 1f)
        {
            Lay(image, distance, white, white, white, alpha);
        }

        /// <summary>An ellipse, near enough for a soft edge.</summary>
        private static float Oval(float x, float y, float cx, float cy, float rx, float ry)
        {
            return (Length((x - cx) / rx, (y - cy) / ry) - 1f) * Math.Min(rx, ry);
        }

        /// <summary>Billows of snow piled up and leaning over to the right, toward the rider, with a few lumps flying ahead.</summary>
        private static SpriteImage SnowFront(string name)
        {
            const int size = 64;
            var image = new SpriteImage(name, size, size, 0, false);
            float Cloud(float x, float y, float grow)
            {
                float d = Oval(x, y, -14f, -14f, 15f + grow, 13f + grow);
                d = Math.Min(d, Oval(x, y, -17f, 2f, 12f + grow, 12f + grow));
                d = Math.Min(d, Oval(x, y, -6f, 13f, 13f + grow, 12f + grow));
                d = Math.Min(d, Oval(x, y, 9f, 15f, 9f + grow, 8f + grow));
                d = Math.Min(d, Oval(x, y, 2f, -8f, 14f + grow, 16f + grow));
                return Math.Min(d, Oval(x, y, 13f, -18f, 13f + grow, 9f + grow));
            }

            // Dark round the edge, for a bar of any colour; shaded below, white where each billow catches the light
            Lay(image, (x, y) => Cloud(x, y, 3f), 0.16f);
            Lay(image, (x, y) => Cloud(x, y, 0f), 0.72f);
            Lay(image, (x, y) => Oval(x, y, -7f, 15f, 11f, 9f), 1f);
            Lay(image, (x, y) => Oval(x, y, -19f, 5f, 8f, 8f), 0.94f);
            Lay(image, (x, y) => Oval(x, y, 9f, 17f, 6.5f, 5f), 0.96f);
            Lay(image, (x, y) => Oval(x, y, 1f, -2f, 10f, 8f), 0.92f);
            Lay(image, (x, y) => Oval(x, y, -16f, -11f, 9f, 7f), 0.86f);
            Lay(image, (x, y) => Oval(x, y, 13f, -15f, 9f, 5f), 0.90f);

            Lay(image, (x, y) => Oval(x, y, 23f, 5f, 5.5f, 5.5f), 0.16f);
            Lay(image, (x, y) => Oval(x, y, 23f, 5f, 3.2f, 3.2f), 1f);
            Lay(image, (x, y) => Oval(x, y, 26f, -7f, 4.2f, 4.2f), 0.16f);
            Lay(image, (x, y) => Oval(x, y, 26f, -7f, 2.2f, 2.2f), 1f);
            return image;
        }

        /// <summary>The mountain with its snow line, for the coin and the medal.</summary>
        private static void Peak(SpriteImage image, float size, float drop, float rock, float snow)
        {
            float[] xs = { -size, -size * 0.12f, size * 0.30f, size * 0.52f, size }, ys = { 0f, size * 1.15f, size * 0.55f, size * 0.80f, 0f };
            float[] a = { xs[0], xs[1], xs[4] }, ay = { -drop, ys[1] - drop, -drop };
            float[] b = { -size * 0.05f, xs[3], xs[4] }, by = { -drop, ys[3] - drop, -drop };
            float Both(float x, float y) => Math.Min(PolygonDistance(x, y, a, ay), PolygonDistance(x, y, b, by));
            Lay(image, Both, rock);
            Lay(image, (x, y) => Math.Max(Both(x, y), size * 0.52f - drop - y + 1.6f * MathF.Abs(x * 0.5f % 4f - 2f)), snow);
        }

        private static SpriteImage CoinFace(string name)
        {
            var image = new SpriteImage(name, 64, 64, 0, true);
            Lay(image, (x, y) => Length(x, y) - 30.5f, 0f, 0.55f);
            Lay(image, (x, y) => Length(x, y) - 28f, 0.92f);
            Lay(image, (x, y) => Math.Max(Length(x, y) - 28f, -(Length(x + 1.2f, y + 2.4f) - 27.5f)), 1f);
            Lay(image, (x, y) => Math.Abs(Length(x, y) - 20.5f) - 1.8f, 0.55f);
            Peak(image, 13.5f, 7f, 0.55f, 0.55f);
            return image;
        }

        /// <summary>A medal hung from two ribbon ends: a toothed edge, a ring and the mountain on it.</summary>
        private static SpriteImage MedalFace(string name)
        {
            var image = new SpriteImage(name, 64, 64, 0, true);
            float[] lx = { -21f, -8f, 1f, -9f }, ly = { 31f, 31f, 8f, 8f };
            float[] rx = { 21f, 8f, -1f, 9f };
            float Ribbon(float x, float y) => Math.Min(PolygonDistance(x, y, lx, ly), PolygonDistance(x, y, rx, ly));
            float Disc(float x, float y) => Length(x, y + 8f) - (21.4f + 1.3f * MathF.Cos(16f * MathF.Atan2(y + 8f, x)));
            Lay(image, (x, y) => Math.Min(Ribbon(x, y), Disc(x, y)) - 2.2f, 0f, 0.5f);
            Lay(image, Ribbon, 0.62f);
            Lay(image, (x, y) => Math.Min(PolygonDistance(x + 3.2f, y, new[] { -14f, -11f, -2f, -5f }, new[] { 31f, 31f, 8f, 8f }),
                PolygonDistance(x - 3.2f, y, new[] { 14f, 11f, 2f, 5f }, new[] { 31f, 31f, 8f, 8f })), 0.80f);
            Lay(image, Disc, 1f);
            Lay(image, (x, y) => Length(x, y + 8f) - 16.6f, 0.66f);
            Lay(image, (x, y) => Length(x, y + 9f) - 15.4f, 0.90f);
            Peak(image, 11.5f, 14f, 0.52f, 1f);
            return image;
        }

        /// <summary>Three quarters of a ring with an arrow's head on its end.</summary>
        private static SpriteImage TurningArrow(string name)
        {
            var image = new SpriteImage(name, 64, 64, 0, true);
            const float radius = 17.5f, wide = 4.4f;
            // Open at the upper right, where the head comes down
            float Arc(float x, float y)
            {
                float angle = MathF.Atan2(y, x) * (180f / MathF.PI);
                float ring = Math.Abs(Length(x, y) - radius) - wide;
                float gap = angle > -8f && angle < 62f ? 1f : -1f;
                if (gap < 0f) return ring;
                float ends = Math.Min(Length(x - radius * MathF.Cos(62f * MathF.PI / 180f), y - radius * MathF.Sin(62f * MathF.PI / 180f)) - wide,
                    Length(x - radius, y + 2f) - wide);
                return ends;
            }
            float[] hx = { radius - 11.5f, radius + 11.5f, radius }, hy = { 0f, 0f, 15f };
            float Shape(float x, float y) => Math.Min(Arc(x, y), PolygonDistance(x, y, hx, hy) - 1f);
            Lay(image, (x, y) => Shape(x, y) - 2.4f, 0f, 0.5f);
            Lay(image, Shape, 1f);
            return image;
        }

        /// <summary>Seen from in front: a high round crown, tufts at the cheeks, a heavy brow and what is under it.</summary>
        private static SpriteImage Head(string name)
        {
            var image = new SpriteImage(name, 64, 64, 0, true);
            float Fur(float x, float y)
            {
                float angle = MathF.Atan2(y + 2f, x);
                float tuft = MathF.Abs(angle * 9f / MathF.PI % 1f);
                float low = Clamp01((8f - y) / 20f);
                float rx = 21.5f + 3.5f * low, ry = 25.5f;
                return (Length(x / rx, (y + 1f) / ry) - 1f - (0.02f + 0.13f * low) * (tuft - 0.35f)) * rx * 0.92f;
            }
            Lay(image, (x, y) => Fur(x, y) - 2.4f, 0.10f, 0.05f, 0.04f, 0.85f);
            Lay(image, Fur, 0.80f, 0.45f, 0.19f);
            // The light on the crown, and the shade of the cheeks
            Lay(image, (x, y) => Math.Max(Fur(x, y), -Oval(x, y, 1.5f, -7f, 23f, 30f)), 0.93f, 0.60f, 0.30f);
            Lay(image, (x, y) => Oval(x, y, 0f, -6.5f, 16f, 14.5f), 0.34f, 0.20f, 0.13f);
            // A muzzle, two holes in it, and the mouth's line
            Lay(image, (x, y) => Oval(x, y, 0f, -13f, 11f, 8f), 0.48f, 0.30f, 0.20f);
            Lay(image, (x, y) => Math.Min(Oval(x, y, -3.6f, -9.5f, 2.2f, 1.8f), Oval(x, y, 3.6f, -9.5f, 2.2f, 1.8f)), 0.10f, 0.05f, 0.04f);
            Lay(image, (x, y) => SegmentDistance(MathF.Abs(x), y, 0f, -15.5f, 7f, -17.5f) - 1.2f, 0.10f, 0.05f, 0.04f);
            // The eyes, and over them the brow, lower toward the middle
            Lay(image, (x, y) => Oval(MathF.Abs(x), y, 8.4f, 0.5f, 4.8f, 4.6f), 1f, 0.90f, 0.55f);
            Lay(image, (x, y) => Length(MathF.Abs(x) - 7.6f, y + 0.2f) - 2.1f, 0.12f, 0.05f, 0.03f);
            Lay(image, (x, y) => SegmentDistance(MathF.Abs(x), y, 0f, 4.2f, 15.5f, 8.2f) - 3.4f, 0.56f, 0.29f, 0.12f);
            return image;
        }

        /// <summary>Crouched on a board going right.</summary>
        private static SpriteImage Rider(string name)
        {
            var image = new SpriteImage(name, 64, 64, 0, true);
            float Board(float x, float y) => Math.Min(SegmentDistance(x, y, -22f, -21f, 20f, -25f),
                Math.Min(SegmentDistance(x, y, 20f, -25f, 27f, -20.5f), SegmentDistance(x, y, -22f, -21f, -28f, -16f))) - 2.8f;
            float Body(float x, float y)
            {
                float d = SegmentDistance(x, y, -12f, -17f, -5f, -7f) - 4.2f;                 // back leg
                d = Math.Min(d, SegmentDistance(x, y, 11f, -19f, 10f, -8f) - 4.2f);           // front leg
                d = Math.Min(d, SegmentDistance(x, y, -5f, -7f, 0f, -3f) - 4.4f);
                d = Math.Min(d, SegmentDistance(x, y, 10f, -8f, 0f, -3f) - 4.4f);
                d = Math.Min(d, SegmentDistance(x, y, -1f, -2f, 5f, 10f) - 6.4f);             // back
                d = Math.Min(d, SegmentDistance(x, y, 5f, 11f, 18f, 4f) - 3.2f);              // arms out
                return Math.Min(d, SegmentDistance(x, y, 3f, 11f, -11f, 7f) - 3.2f);
            }
            float Skull(float x, float y) => Length(x - 9.5f, y - 20.5f) - 7.6f;
            Lay(image, (x, y) => Math.Min(Math.Min(Board(x, y), Body(x, y)), Skull(x, y)) - 2.4f, 0f, 0.55f);
            Lay(image, Board, 1f);
            Lay(image, Body, 1f);
            Lay(image, Skull, 1f);
            return image;
        }
    }
}
