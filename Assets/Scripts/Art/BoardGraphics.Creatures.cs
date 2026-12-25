using System;

namespace Shredsquatch.Art
{
    // The tops with somebody on them: KOI, DRAGON and YETI, and the bent bodies and the fur they are made with.
    public static partial class BoardGraphics
    {
        // ---- long bodies and fur ------------------------------------------------------------------------

        /// <summary>
        /// A body that bends: a smooth line from the head (0) to the tail (1) with a width of its own at every
        /// place. It tells the painter where on the body a point of the board lies, for scales and spots.
        /// </summary>
        private sealed class Spine
        {
            private const int Pieces = 60;

            private readonly float[] _x = new float[Pieces + 1], _y = new float[Pieces + 1], _half = new float[Pieces + 1];

            /// <summary>Its length in board widths.</summary>
            public readonly float Length;

            public Spine(Func<float, float> half, params float[] through)
            {
                // Many short steps along the curve first, then even ones
                int n = through.Length / 2, fine = (n - 1) * 24;
                var fx = new float[fine + 1];
                var fy = new float[fine + 1];
                var far = new float[fine + 1];
                for (int i = 0; i <= fine; i++)
                {
                    int a = Math.Min(i / 24, n - 2), p = Math.Max(a - 1, 0), b = a + 1, q = Math.Min(a + 2, n - 1);
                    float t = i / 24f - a;
                    fx[i] = Between4(through[p * 2], through[a * 2], through[b * 2], through[q * 2], t);
                    fy[i] = Between4(through[p * 2 + 1], through[a * 2 + 1], through[b * 2 + 1], through[q * 2 + 1], t);
                    if (i > 0) far[i] = far[i - 1] + MathF.Sqrt((fx[i] - fx[i - 1]) * (fx[i] - fx[i - 1]) + (fy[i] - fy[i - 1]) * (fy[i] - fy[i - 1]));
                }
                Length = far[fine];
                int at = 0;
                for (int i = 0; i <= Pieces; i++)
                {
                    float want = Length * i / Pieces;
                    while (at < fine - 1 && far[at + 1] < want) at++;
                    float t = Math.Clamp((want - far[at]) / MathF.Max(far[at + 1] - far[at], 1e-6f), 0f, 1f);
                    _x[i] = fx[at] + (fx[at + 1] - fx[at]) * t;
                    _y[i] = fy[at] + (fy[at + 1] - fy[at]) * t;
                    _half[i] = half((float)i / Pieces);
                }
            }

            private static float Between4(float p, float a, float b, float q, float t)
            {
                return a + 0.5f * t * (b - p + t * (2f * p - 5f * a + 4f * b - q + t * (3f * (a - b) + q - p)));
            }

            /// <summary>The place t along it, across halves of its width to the side: which way it runs there, and half its width.</summary>
            public void At(float t, float across, out float x, out float y, out float dx, out float dy, out float half)
            {
                float f = Math.Clamp(t, 0f, 1f) * Pieces;
                int i = Math.Min((int)f, Pieces - 1);
                f -= i;
                Way(i, out float ax, out float ay);
                Way(i + 1, out float bx, out float by);
                dx = ax + (bx - ax) * f;
                dy = ay + (by - ay) * f;
                float length = MathF.Sqrt(dx * dx + dy * dy);
                dx /= length;
                dy /= length;
                half = _half[i] + (_half[i + 1] - _half[i]) * f;
                x = _x[i] + (_x[i + 1] - _x[i]) * f - dy * half * across;
                y = _y[i] + (_y[i + 1] - _y[i]) * f + dx * half * across;
            }

            private void Way(int i, out float dx, out float dy)
            {
                int a = Math.Max(i - 1, 0), b = Math.Min(i + 1, Pieces);
                dx = _x[b] - _x[a];
                dy = _y[b] - _y[a];
                float length = MathF.Max(MathF.Sqrt(dx * dx + dy * dy), 1e-6f);
                dx /= length;
                dy /= length;
            }

            /// <summary>Opens the stencil over the whole body, so much wider all round.</summary>
            public void Shape(Canvas c, float grow = 0f)
            {
                var at = new float[(Pieces + 1) * 4];
                for (int i = 0; i <= Pieces; i++)
                {
                    Way(i, out float dx, out float dy);
                    float r = _half[i] + grow;
                    at[i * 2] = _x[i] - dy * r;
                    at[i * 2 + 1] = _y[i] + dx * r;
                    int back = at.Length - 2 - i * 2;
                    at[back] = _x[i] + dy * r;
                    at[back + 1] = _y[i] - dx * r;
                }
                c.Poly(at);
            }

            private void Nearer(float x, float y, int i, ref float best, ref int at)
            {
                float ex = x - _x[i], ey = y - _y[i], far = ex * ex + ey * ey;
                if (far >= best) return;
                best = far;
                at = i;
            }

            /// <summary>Where on the body a point is: how far along (0 to 1) and how far aside (-1 to 1).</summary>
            public void Find(float x, float y, out float along, out float across)
            {
                float best = float.MaxValue;
                int at = 0;
                // Every fourth place first, then those round the nearest of them
                for (int i = 0; i <= Pieces; i += 4) Nearer(x, y, i, ref best, ref at);
                int last = Math.Min(at + 3, Pieces);
                for (int i = Math.Max(at - 3, 0); i <= last; i++) Nearer(x, y, i, ref best, ref at);
                // On the piece before that place or the one after it
                float px = x - _x[at], py = y - _y[at];
                Way(at, out float wx, out float wy);
                int from = px * wx + py * wy < 0f ? Math.Max(at - 1, 0) : Math.Min(at, Pieces - 1);
                float sx = _x[from + 1] - _x[from], sy = _y[from + 1] - _y[from];
                float t = Math.Clamp(((x - _x[from]) * sx + (y - _y[from]) * sy) / MathF.Max(sx * sx + sy * sy, 1e-9f), 0f, 1f);
                float ox = x - _x[from] - sx * t, oy = y - _y[from] - sy * t;
                float half = _half[from] + (_half[from + 1] - _half[from]) * t;
                float aside = MathF.Sqrt(ox * ox + oy * oy) / MathF.Max(half, 1e-4f);
                along = (from + t) / Pieces;
                across = sx * oy - sy * ox < 0f ? -aside : aside;
            }
        }

        // The turn of a frame whose down runs that way
        private static float Turn(float dx, float dy) => MathF.Atan2(-dx, dy) * 180f / MathF.PI;

        /// <summary>
        /// A shape through the points with fur for an edge: locks that point outwards and hang by so much.
        /// The points go round clockwise. A rim makes it so much larger all round.
        /// </summary>
        private static void Fur(Canvas c, float lockLength, float hang, float rim, int seed, params float[] at)
        {
            int n = at.Length / 2;
            var x = new float[n * 24];
            var y = new float[n * 24];
            int count = 0;
            float step = lockLength * 0.62f, left = 0f, lastX = at[0], lastY = at[1];
            for (int i = 0; i < n; i++)
            {
                int p = (i + n - 1) % n, b = (i + 1) % n, q = (i + 2) % n;
                for (int s = 1; s <= 40; s++)
                {
                    float t = s / 40f, t2 = t * t, t3 = t2 * t;
                    float kp = -0.5f * t3 + t2 - 0.5f * t, ka = 1.5f * t3 - 2.5f * t2 + 1f, kb = -1.5f * t3 + 2f * t2 + 0.5f * t, kq = 0.5f * t3 - 0.5f * t2;
                    float px = kp * at[p * 2] + ka * at[i * 2] + kb * at[b * 2] + kq * at[q * 2], py = kp * at[p * 2 + 1] + ka * at[i * 2 + 1] + kb * at[b * 2 + 1] + kq * at[q * 2 + 1];
                    left += MathF.Sqrt((px - lastX) * (px - lastX) + (py - lastY) * (py - lastY));
                    lastX = px;
                    lastY = py;
                    if (left < step || count == x.Length) continue;
                    left = 0f;
                    x[count] = px;
                    y[count++] = py;
                }
            }
            var edge = new float[count * 4];
            for (int i = 0; i < count; i++)
            {
                int b = (i + 1) % count;
                float dx = x[b] - x[i], dy = y[b] - y[i], length = MathF.Max(MathF.Sqrt(dx * dx + dy * dy), 1e-5f), far = lockLength * (0.55f + 0.75f * Speck(i, 3, seed));
                edge[i * 4] = x[i];
                edge[i * 4 + 1] = y[i];
                edge[i * 4 + 2] = x[i] + dx * 0.5f + dy / length * far;
                edge[i * 4 + 3] = y[i] + dy * 0.5f - dx / length * far + hang * far;
            }
            c.Poly(edge);
            if (rim <= 0f) return;
            Array.Resize(ref edge, edge.Length + 2);
            edge[edge.Length - 2] = edge[0];
            edge[edge.Length - 1] = edge[1];
            c.Line(rim * 2f, edge);
        }

        // ---- KOI ---------------------------------------------------------------------------------------

        private static void KoiTop(Canvas c)
        {
            c.Fade((0f, 0x1A7F86), (1.6f, 0x0F6272), (3.2f, 0x0B4C62), (5f, 0x0A3A52));
            // Light on the floor of the pond: a net of thin bright lines, drawn by where two waves meet
            c.Wash(0x80EEDB, (x, y) =>
            {
                float wx = x * 4.2f + 0.8f * Noise(x * 3f, y * 3f, 1201), wy = y * 4.2f + 0.8f * Noise(x * 3f + 9f, y * 3f, 1202);
                float a = 1f - MathF.Abs(2f * Noise(wx, wy, 1203) - 1f), b = 1f - MathF.Abs(2f * Noise(wx * 1.4f + 5f, wy * 1.4f, 1204) - 1f);
                return 0.34f * Ramp(0.8f, 1f, a) + 0.22f * Ramp(0.82f, 1f, b);
            });

            // Rings where they came up for a crumb
            float[] rings = { 0.8f, 0.42f, 0.2f, 0.16f, 2.62f, 0.17f, 0.86f, 4.86f, 0.2f };
            for (int i = 0; i < rings.Length; i += 3)
            {
                for (int k = 1; k <= 3; k++) c.Arc(0.016f - 0.003f * k, rings[i], rings[i + 1], rings[i + 2] * k * 0.5f, rings[i + 2] * k * 0.42f);
            }
            c.Ink(0xC8F4EA, 0.5f);

            // The white one goes up and the golden one goes down
            var white = new Spine(t => 0.182f * Carp(t), 0.63f, 0.68f, 0.42f, 1.02f, 0.4f, 1.42f, 0.6f, 1.86f, 0.58f, 2.16f);
            var gold = new Spine(t => 0.176f * Carp(t), 0.36f, 4.42f, 0.6f, 4.08f, 0.62f, 3.68f, 0.42f, 3.26f, 0.45f, 2.95f);
            Koi(c, white, 0xFFF6EA, 0xF4491C, 0x20202C, 1211);
            Koi(c, gold, 0xFFB12B, 0xF6681A, 0xFFF0CF, 1223);

            LilyPad(c, 0.13f, 0.66f, 0.2f, 25f, 0x4FA84A);
            LilyPad(c, 0.93f, 1.62f, 0.22f, 200f, 0x3E9650);
            LilyPad(c, 0.09f, 2.02f, 0.15f, 60f, 0x5DB548);
            LilyPad(c, 0.88f, 2.72f, 0.15f, 150f, 0x57AF4B);
            LilyPad(c, 0.09f, 3.75f, 0.24f, -20f, 0x3E9650);
            LilyPad(c, 0.86f, 4.5f, 0.17f, 120f, 0x4FA84A);
            Lotus(c, 0.88f, 1.6f, 0.17f, -15f);
            Lotus(c, 0.15f, 3.76f, 0.19f, 20f);
        }

        // How wide a koi is along its length: a blunt head, broad shoulders, a thin wrist before the tail
        private static float Carp(float t)
        {
            if (t < 0.3f)
            {
                float s = 1f - t / 0.3f;
                return MathF.Max(0.02f, MathF.Sqrt(MathF.Max(0f, 1f - s * s * MathF.Sqrt(s))) * (0.9f + 0.1f * t / 0.3f));
            }
            float r = (t - 0.3f) / 0.7f;
            return 1f - 0.78f * r * r * (1.6f - 0.6f * r);
        }

        private static void KoiFins(Canvas c, Spine fish, float wide)
        {
            // The tail: a veil in two parts
            fish.At(1f, 0f, out float x, out float y, out float dx, out float dy, out _);
            c.Slant(x, y, -dy * wide, dx * wide, dx * wide, dy * wide);
            c.Blob(-0.16f, -0.3f, 0.16f, -0.3f, 0.5f, 0.5f, 0.98f, 1.35f, 1.14f, 2.3f, 0.8f, 2f, 0.44f, 1.7f, 0.1f, 1.05f, -0.16f, 1.75f, -0.5f, 2.35f, -0.92f, 2.6f, -0.86f, 1.5f, -0.48f, 0.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                fish.At(0.3f, side * 0.85f, out x, out y, out dx, out dy, out _);
                float ox = -dy * side, oy = dx * side;
                c.Slant(x, y, dx * wide, dy * wide, (ox * 0.8f + dx * 0.6f) * wide, (oy * 0.8f + dy * 0.6f) * wide);
                c.Blob(-0.24f, -0.2f, 0.26f, -0.2f, 0.62f, 0.45f, 0.82f, 1.05f, 0.4f, 1.24f, -0.08f, 1.16f, -0.34f, 0.7f);
                fish.At(0.62f, side * 0.8f, out x, out y, out dx, out dy, out _);
                ox = -dy * side;
                oy = dx * side;
                c.Slant(x, y, dx * wide, dy * wide, (ox * 0.7f + dx * 0.7f) * wide, (oy * 0.7f + dy * 0.7f) * wide);
                c.Blob(-0.16f, -0.15f, 0.18f, -0.15f, 0.44f, 0.4f, 0.46f, 0.74f, 0.1f, 0.68f, -0.14f, 0.4f);
            }
            c.Frame();
        }

        private static void Koi(Canvas c, Spine fish, uint skin, uint patch, uint spot, int seed)
        {
            const float Wide = 0.18f;
            // Its shadow lies on the floor
            c.Frame(0.055f, 0.1f, 1f);
            fish.Shape(c);
            c.Frame();
            c.Ink(0x052636, 0.5f);

            KoiFins(c, fish, Wide);
            ArtColor pale = Mix(Hex(skin), new ArtColor(1f, 1f, 1f), 0.35f), warm = Hex(patch);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                fish.Find(x, y, out float along, out float across);
                color = Mix(warm, pale, Ramp(1f, 2.4f, MathF.Abs(across) + (along > 0.97f ? 0.9f : 0f)));
                return 0.86f;
            });
            // The rays in the fins
            fish.At(1f, 0f, out float tx, out float ty, out float dx, out float dy, out _);
            c.Slant(tx, ty, -dy * Wide, dx * Wide, dx * Wide, dy * Wide);
            for (int i = 0; i < 9; i++)
            {
                float s = (i - 4) / 4f, end = 1.05f + 1.1f * MathF.Abs(s);
                c.Brush(0.02f, 0.05f, 0.01f, s * 0.1f, 0f, s * 0.42f, end * 0.45f, s * 0.92f, end);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                fish.At(0.3f, side * 0.85f, out tx, out ty, out dx, out dy, out _);
                float ox = -dy * side, oy = dx * side;
                c.Slant(tx, ty, dx * Wide, dy * Wide, (ox * 0.8f + dx * 0.6f) * Wide, (oy * 0.8f + dy * 0.6f) * Wide);
                for (int i = 0; i < 6; i++) c.Brush(0.02f, 0.05f, 0.01f, -0.1f + i * 0.05f, 0.1f, -0.16f + i * 0.13f, 0.6f, -0.2f + i * 0.17f, 1.08f);
            }
            c.Frame();
            c.Ink(patch, 0.55f);

            // The body: spots that lie on it as it bends, scales, and rounder towards the sides
            ArtColor body = Hex(skin), dark = Hex(spot);
            fish.Shape(c);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                fish.Find(x, y, out float along, out float across);
                float u = along * fish.Length / Wide, spots = Noise(u * 0.62f + 3.1f, across * 0.9f + 4f, seed) + 0.25f * (Noise(u * 2.6f, across * 2.6f, seed + 1) - 0.5f);
                color = Mix(body, warm, Ramp(0.5f, 0.54f, spots));
                float few = Noise(u * 1.1f + 11f, across * 1.3f, seed + 2) + 0.2f * (Noise(u * 4f, across * 4f, seed + 3) - 0.5f);
                color = Mix(color, dark, Ramp(0.69f, 0.72f, few) * Ramp(0.16f, 0.24f, along));
                // Scales: rows of arcs, each row half a scale on
                if (along > 0.24f)
                {
                    float v = u * 5.2f, w = across * 3.4f;
                    int row = (int)MathF.Floor(v);
                    float sx = w + 0.5f * (row & 1);
                    sx -= MathF.Floor(sx) + 0.5f;
                    float sy = v - row, rim = MathF.Abs(MathF.Sqrt(sx * sx * 2.4f + sy * sy) - 0.82f);
                    color = color.Scaled(1f - 0.17f * (1f - Ramp(0.06f, 0.26f, rim)) * Ramp(0.24f, 0.34f, along));
                }
                float round = across * across;
                color = Mix(color, new ArtColor(0.1f, 0.24f, 0.36f), 0.42f * round * round);
                color = Mix(color, new ArtColor(1f, 1f, 1f), 0.3f * MathF.Exp(-14f * (across - 0.25f) * (across - 0.25f)) * (1f - along));
                return 1f;
            });

            // The fin on its back, the gills, eyes and whiskers
            var back = new float[14];
            for (int i = 0; i < 7; i++) fish.At(0.36f + i * 0.055f, -0.06f + 0.14f * MathF.Sin(i * 1.05f), out back[i * 2], out back[i * 2 + 1], out _, out _, out _);
            c.Brush(0.006f, 0.062f, 0.012f, back);
            c.Ink(Mix(warm, new ArtColor(0.5f, 0.1f, 0.05f), 0.35f));
            c.Brush(0.002f, 0.014f, 0.002f, back);
            c.Ink(pale, 0.8f);
            for (int side = -1; side <= 1; side += 2)
            {
                var gill = new float[6];
                for (int i = 0; i < 3; i++) fish.At(0.17f + (i == 1 ? 0.045f : 0f) - (i == 2 ? 0.02f : 0f), side * (0.2f + i * 0.34f), out gill[i * 2], out gill[i * 2 + 1], out _, out _, out _);
                c.Brush(0.003f, 0.012f, 0.003f, gill);
                fish.At(0.025f, side * 0.7f, out float x0, out float y0, out dx, out dy, out _);
                c.Brush(0.014f, 0.01f, 0.003f, x0, y0, x0 - dy * side * 0.06f - dx * 0.03f, y0 + dx * side * 0.06f - dy * 0.03f, x0 - dy * side * 0.12f + dx * 0.03f, y0 + dx * side * 0.12f + dy * 0.03f);
            }
            c.Ink(0x7A2A1C, 0.75f);
            for (int side = -1; side <= 1; side += 2)
            {
                fish.At(0.085f, side * 0.74f, out float x0, out float y0, out _, out _, out _);
                c.Dot(x0, y0, 0.026f);
            }
            c.Ink(0x14141C);
            for (int side = -1; side <= 1; side += 2)
            {
                fish.At(0.075f, side * 0.7f, out float x0, out float y0, out _, out _, out _);
                c.Dot(x0, y0, 0.009f);
            }
            c.Ink(0xFFFFFF);
        }

        private static void LilyPad(Canvas c, float x, float y, float r, float degrees, uint green)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                c.Frame(x + (pass == 0 ? 0.035f : 0f), y + (pass == 0 ? 0.06f : 0f), r, degrees);
                const int Points = 30;
                var at = new float[(Points + 2) * 2];
                for (int i = 0; i <= Points; i++)
                {
                    float a = (0.09f + 0.82f * i / Points) * 2f * MathF.PI - 0.5f * MathF.PI, far = 1f + 0.03f * MathF.Sin(i * 2.3f);
                    at[i * 2] = MathF.Cos(a) * far;
                    at[i * 2 + 1] = MathF.Sin(a) * far;
                }
                at[Points * 2 + 2] = 0f;
                at[Points * 2 + 3] = -0.06f;
                c.Poly(at);
                c.Frame();
                if (pass == 0)
                {
                    c.Ink(0x052636, 0.5f);
                    continue;
                }
                ArtColor leaf = Hex(green);
                c.Ink((float px, float py, ref ArtColor color) =>
                {
                    float far = MathF.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / r;
                    color = Mix(leaf.Scaled(1.18f), leaf.Scaled(0.72f), Ramp(0.1f, 1f, far) + 0.3f * (Noise(px * 14f, py * 14f, 1241) - 0.5f));
                    if (far > 0.93f) color = Mix(color, new ArtColor(0.78f, 0.9f, 0.5f), 0.7f);
                    return 1f;
                });
            }
            c.Frame(x, y, r, degrees);
            for (int i = 0; i < 9; i++)
            {
                float a = (0.14f + 0.72f * i / 8f) * 2f * MathF.PI - 0.5f * MathF.PI;
                c.Brush(0.05f, 0.03f, 0.01f, 0f, 0f, MathF.Cos(a) * 0.45f, MathF.Sin(a) * 0.45f, MathF.Cos(a) * 0.86f, MathF.Sin(a) * 0.86f);
            }
            c.Frame();
            c.Ink(0xC4E48A, 0.55f);
        }

        // A water lily from above: three rings of pointed petals round a yellow heart
        private static void Lotus(Canvas c, float x, float y, float r, float degrees)
        {
            uint[] petals = { 0xE85A92, 0xF78DB6, 0xFFC6DA };
            for (int ring = 0; ring < 3; ring++)
            {
                float far = r * (1f - ring * 0.27f);
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        c.Frame(x, y, far, degrees + i * 45f + ring * 22.5f);
                        float g = pass == 0 ? 0.045f : 0f;
                        c.Outline(new[] { 0f, 0.05f, -0.24f - g, -0.45f, -0.17f - g, -0.76f, 0f, -1f - g }, new[] { 0f, -1f - g, 0.17f + g, -0.76f, 0.24f + g, -0.45f, 0f, 0.05f });
                    }
                    c.Frame();
                    if (pass == 0) c.Ink(0xA62C64, 0.7f);
                    else c.Ink(petals[ring]);
                }
            }
            c.Dot(x, y, r * 0.2f);
            c.Ink(0xFFD23F);
            for (int i = 0; i < 7; i++) c.Dot(x + MathF.Cos(i * 0.9f) * r * 0.12f, y + MathF.Sin(i * 0.9f) * r * 0.12f, r * 0.035f);
            c.Ink(0xD98A1C);
        }

        // ---- DRAGON ------------------------------------------------------------------------------------

        private static void DragonTop(Canvas c)
        {
            c.Fade((0f, 0xA5121D), (1.4f, 0x8E0E1C), (3.2f, 0x5E0A1A), (5f, 0x3A0716));
            // Woven into the ground: rows of round waves, as on a silk robe
            for (int row = 0; row < 28; row++)
            {
                for (int i = -1; i < 5; i++)
                {
                    float x = (i + 0.5f * (row & 1)) * 0.25f + 0.02f, y = row * 0.185f;
                    for (int k = 1; k <= 3; k++) c.Arc(0.006f, x, y, 0.042f * k, 0.042f * k, 180f, 360f);
                }
            }
            c.Ink(0xE0483A, 0.3f);

            // The sun behind its head
            c.Dot(0.5f, 0.93f, 0.44f);
            c.Ink(0xFFC23E, 0.18f);
            c.Dot(0.5f, 0.93f, 0.38f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFF9A2E, 0xE3301F, Ramp(0.6f, 1.35f, y));
                return 1f;
            });

            Cloud(c, 0.86f, 1.96f, 0.3f, false);
            Cloud(c, 0.1f, 2.62f, 0.32f, true);
            Cloud(c, 0.9f, 3.22f, 0.3f, false);
            Cloud(c, 0.1f, 3.92f, 0.3f, true);

            var body = new Spine(t => 0.018f + 0.128f * MathF.Pow(MathF.Max(0f, 1f - t), 0.62f) * (0.78f + 0.22f * Ramp(0f, 0.18f, t)),
                0.66f, 0.98f, 0.84f, 1.24f, 0.7f, 1.56f, 0.38f, 1.74f, 0.2f, 2.04f, 0.4f, 2.34f, 0.7f, 2.52f, 0.8f, 2.84f, 0.56f, 3.12f, 0.28f, 3.3f, 0.24f, 3.62f, 0.52f, 3.84f, 0.72f, 4.06f, 0.6f, 4.36f, 0.36f, 4.46f, 0.3f, 4.68f);

            // First all of it a little larger in the darkest red, then each part in its colours
            for (int pass = 0; pass < 2; pass++)
            {
                float grow = pass == 0 ? 0.024f : 0f;
                DragonFlame(c, body, grow);
                if (pass == 0) c.Ink(0x24040E);
                else c.Ink((float x, float y, ref ArtColor color) =>
                {
                    color = Mix(0xFF7A24, 0xE02A1C, Noise(x * 9f, y * 9f, 1301));
                    return 1f;
                });
                if (pass == 1)
                {
                    body.Shape(c, 0.02f);
                    DragonLegs(c, body, 0.02f);
                    c.Ink(0x24040E);
                }
                DragonLegs(c, body, grow);
                if (pass == 0)
                {
                    body.Shape(c, grow);
                    c.Ink(0x24040E);
                    continue;
                }
                c.Ink((float x, float y, ref ArtColor color) =>
                {
                    // Smaller scales than on its body
                    float v = y * 26f + 0.4f * MathF.Sin(x * 30f), w = x * 24f;
                    int row = (int)MathF.Floor(v);
                    w += 0.5f * (row & 1);
                    w -= MathF.Floor(w) + 0.5f;
                    v -= row;
                    color = Mix(0xFFCB4C, 0xD9801C, Ramp(0.35f, 1f, MathF.Sqrt(w * w * 2.4f + v * v)));
                    return 1f;
                });
            }

            body.Shape(c);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                body.Find(x, y, out float along, out float across);
                float u = along * body.Length;
                if (across > 0.42f)
                {
                    // Plates across its belly
                    float plate = u * 15f;
                    plate -= MathF.Floor(plate);
                    color = Mix(0xFFF0BE, 0xE8B45A, Ramp(0.3f, 1f, plate)).Scaled(1f - 0.28f * Ramp(0.75f, 1f, across));
                    if (across < 0.52f) color = Mix(color, new ArtColor(0.45f, 0.13f, 0.04f), 0.65f);
                    return 1f;
                }
                // Scales over the rest, laid like tiles towards the tail
                float v = u * 21f, w = (across + 1f) * 2.9f;
                int row = (int)MathF.Floor(v);
                float sx = w + 0.5f * (row & 1);
                sx -= MathF.Floor(sx) + 0.5f;
                float sy = v - row, far = MathF.Sqrt(sx * sx * 3.2f + sy * sy);
                color = Mix(0xFFD75A, 0xE8871F, Ramp(0.05f, 0.95f, far));
                color = Mix(color, new ArtColor(0.5f, 0.14f, 0.04f), 0.8f * (1f - Ramp(0.05f, 0.24f, MathF.Abs(far - 0.94f))));
                color = color.Scaled(1.06f - 0.4f * Ramp(-0.3f, -1f, across));
                return 1f;
            });

            DragonHead(c);

            // The pearl it is after, with a flame of its own
            for (int pass = 0; pass < 3; pass++)
            {
                float g = pass == 0 ? 0.035f : pass == 1 ? 0f : -0.05f, far = pass == 2 ? 0.72f : 1f;
                c.Brush(0.19f + g, 0.13f + g, 0f, 0.24f, 0.4f, 0.24f + 0.13f * far, 0.4f - 0.09f * far, 0.24f + 0.2f * far, 0.4f - 0.27f * far);
                c.Brush(0.19f + g, 0.12f + g, 0f, 0.22f, 0.4f, 0.22f + 0.01f * far, 0.4f - 0.18f * far, 0.22f + 0.1f * far, 0.4f - 0.33f * far);
                c.Brush(0.19f + g, 0.12f + g, 0f, 0.24f, 0.42f, 0.24f + 0.16f * far, 0.42f + 0.03f * far, 0.24f + 0.32f * far, 0.42f - 0.08f * far);
                c.Dot(0.22f, 0.42f, 0.105f + g * 0.5f);
                c.Ink(pass == 0 ? 0x24040Eu : pass == 1 ? 0xFF7A1Eu : 0xFFD23Au);
            }
            c.Dot(0.22f, 0.42f, 0.1f);
            c.Ink(0x24040E);
            c.Dot(0.22f, 0.42f, 0.087f);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                float far = MathF.Sqrt((x - 0.19f) * (x - 0.19f) + (y - 0.385f) * (y - 0.385f));
                color = Mix(0xFFFFFF, 0x9CC7E8, Ramp(0.01f, 0.12f, far));
                return 1f;
            });
        }

        // The crest along its back and the brush at the end of its tail
        private static void DragonFlame(Canvas c, Spine body, float grow)
        {
            const int Spikes = 46;
            for (int i = 1; i < Spikes; i++)
            {
                float t = (float)i / Spikes, tall = 0.085f * MathF.Sqrt(1f - t * 0.75f);
                body.At(t, -0.9f, out float x, out float y, out float dx, out float dy, out _);
                float ox = dy, oy = -dx;
                c.Brush(0.05f + grow * 2f, 0.036f + grow * 2f, grow * 1.4f, x, y, x + ox * tall * 0.6f + dx * tall * 0.3f, y + oy * tall * 0.6f + dy * tall * 0.3f, x + ox * tall + dx * tall * 0.95f, y + oy * tall + dy * tall * 0.95f);
            }
            body.At(1f, 0f, out float ex, out float ey, out _, out _, out _);
            float[] tips = { -0.14f, 0.12f, 0.02f, 0.2f, 0.16f, 0.17f, 0.24f, 0.05f };
            for (int i = 0; i < tips.Length; i += 2)
            {
                c.Brush(0.05f + grow * 2f, 0.06f + grow * 2f, grow * 1.4f, ex, ey - 0.03f, ex + tips[i] * 0.4f, ey + tips[i + 1] * 0.65f, ex + tips[i], ey + tips[i + 1]);
            }
        }

        private static void DragonLegs(Canvas c, Spine body, float grow)
        {
            // Each leg: where it leaves the body, its knee and its foot
            float[] legs = { 0.2f, 0.26f, 1.44f, 0.16f, 1.6f, 0.3f, 0.66f, 2.12f, 0.8f, 2.06f, 0.55f, 0.28f, 2.92f, 0.15f, 3.02f, 0.73f, 0.7f, 3.56f, 0.84f, 3.7f };
            for (int i = 0; i < legs.Length; i += 5)
            {
                body.At(legs[i], 0f, out float x, out float y, out _, out _, out float half);
                float kx = legs[i + 1], ky = legs[i + 2], fx = legs[i + 3], fy = legs[i + 4], g = grow * 2f;
                c.Brush(half * 1.3f + g, 0.1f + g, 0.055f + g, x, y, kx, ky, fx, fy);
                float wx = fx - kx, wy = fy - ky, length = MathF.Sqrt(wx * wx + wy * wy);
                wx /= length;
                wy /= length;
                c.Dot(fx, fy, 0.04f + grow);
                for (int k = -1; k <= 1; k++)
                {
                    float a = k * 0.75f, cx = wx * MathF.Cos(a) - wy * MathF.Sin(a), cy = wx * MathF.Sin(a) + wy * MathF.Cos(a);
                    c.Brush(0.04f + g, 0.034f + g, grow, fx, fy, fx + cx * 0.055f, fy + cy * 0.055f, fx + cx * 0.09f + 0.01f, fy + cy * 0.09f + 0.03f);
                }
            }
        }

        // From the side, looking left: about 110 from the back of its jaw to its nose
        private static void DragonHead(Canvas c)
        {
            const float X = 0.7f, Y = 0.98f, Size = 0.0056f, Lean = 10f;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 8f : 0f;
                // The mane
                c.Frame(X, Y, Size, Lean);
                float[] mane = { -8, -26, 26, -52, 0, -18, 44, -34, 4, -6, 52, -12, 4, 6, 50, 12, 0, 16, 40, 34, -10, 22, 18, 50, -20, 26, -8, 56 };
                for (int i = 0; i < mane.Length; i += 4)
                {
                    float x0 = mane[i], y0 = mane[i + 1], x1 = mane[i + 2], y1 = mane[i + 3];
                    c.Brush(20f + g, 18f + g, g * 0.6f, x0, y0, (x0 + x1) * 0.5f + 3f, (y0 + y1) * 0.5f + 6f, x1, y1);
                }
                c.Frame();
                if (pass == 0) c.Ink(0x24040E);
                else c.Ink((float x, float y, ref ArtColor color) =>
                {
                    color = Mix(0xFF8A2A, 0xD8241C, Ramp(0.62f, 0.95f, x));
                    return 1f;
                });
            }

            // Horns, forked like a stag's
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 8f : 0f;
                c.Frame(X, Y, Size, Lean);
                c.Brush(12f + g, 9f + g, 1f + g, -20, -28, -2, -52, 22, -66, 34, -84);
                c.Brush(7f + g, 6f + g, 1f + g, 2, -56, 4, -70, 0, -84);
                c.Brush(11f + g, 8f + g, 1f + g, -36, -32, -30, -56, -14, -74, -10, -92);
                c.Brush(6f + g, 5f + g, 1f + g, -26, -64, -32, -74, -40, -84);
                c.Frame();
                c.Ink(pass == 0 ? 0x24040Eu : 0xFFF1CDu);
            }

            c.Frame(X, Y, Size, Lean);
            float[] top = { 6, 14, 10, -10, 0, -28, -20, -38, -38, -36, -50, -25, -66, -22, -82, -31, -97, -30, -106, -18, -104, -6, -90, -3, -72, -5, -54, 0, -34, 10 };
            float[] jaw = { 6, 14, -34, 10, -52, 15, -70, 22, -86, 20, -96, 12, -99, 20, -90, 33, -70, 38, -44, 36, -16, 32 };
            // The mouth behind the teeth
            c.Blob(top);
            c.Blob(jaw);
            c.Poly(-34, 0, -100, -8, -96, 18, -34, 20);
            c.Curve(9f, 6, 14, 10, -10, 0, -28, -20, -38, -38, -36, -50, -25, -66, -22, -82, -31, -97, -30, -106, -18, -104, -6);
            c.Curve(9f, -96, 12, -99, 20, -90, 33, -70, 38, -44, 36, -16, 32, 6, 20);
            c.Ink(0x24040E);
            c.Poly(-32, 6, -92, -4, -90, 18, -60, 20);
            c.Ink(0xB01024);
            c.Brush(9f, 10f, 2f, -40, 12, -66, 8, -92, 10, -112, 2, -118, 8);
            c.Ink(0xFF6A6A);
            // Teeth
            c.Poly(-101, -8, -90, -5, -95, 11);
            c.Poly(-84, -6, -76, -7, -80, 4);
            c.Poly(-70, -7, -62, -5, -66, 5);
            c.Poly(-94, 16, -84, 22, -90, 3);
            c.Poly(-76, 21, -68, 21, -72, 10);
            c.Ink(0xFFFDF2);
            c.Blob(jaw);
            c.Ink(0xE99A2B);
            c.Blob(top);
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFDA62, 0xF09A28, Ramp(0.72f, 1.02f, y));
                return 1f;
            });
            // Its cheek, lip and nose
            c.Curve(3f, -34, 10, -54, 1, -72, -4, -90, -2, -103, -6);
            c.Brush(1f, 4f, 1f, -30, 16, -16, 8, -10, -8, -16, -20);
            c.Brush(1f, 4f, 2f, -98, -14, -92, -20, -84, -18);
            c.Brush(1f, 3f, 1f, -58, -14, -66, -10, -76, -12);
            c.Brush(1f, 3f, 1f, -56, -8, -64, -5, -74, -7);
            c.Ink(0x7A2010);
            // The eye under a heavy brow
            c.Ellipse(-38, -20, 11f, 8.5f, -14f);
            c.Ink(0x24040E);
            c.Ellipse(-38, -19.5f, 8.5f, 6.2f, -14f);
            c.Ink(0xF7FFE0);
            c.Ellipse(-40, -19.5f, 3.6f, 5.4f);
            c.Ink(0x0B7A4A);
            c.Ellipse(-40, -19.5f, 1.7f, 4.4f);
            c.Ink(0x10100E);
            c.Brush(3f, 9f, 2f, -52, -22, -40, -31, -24, -30, -10, -40);
            c.Ink(0xE02A1C);
            // Beard and whiskers
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 7f : 0f;
                c.Frame(X, Y, Size, Lean);
                c.Brush(14f + g, 11f + g, g * 0.5f, -84, 29, -86, 46, -72, 62);
                c.Brush(14f + g, 11f + g, g * 0.5f, -68, 34, -66, 50, -50, 62);
                c.Frame();
                c.Ink(pass == 0 ? 0x24040Eu : 0xFF7A24u);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.02f : 0f;
                c.Brush(0.028f + g, 0.02f + g, 0.004f + g, 0.12f, 0.78f, 0.045f, 0.9f, 0.13f, 1.06f, 0.07f, 1.22f, 0.15f, 1.36f);
                c.Brush(0.028f + g, 0.02f + g, 0.004f + g, 0.17f, 0.75f, 0.14f, 0.62f, 0.3f, 0.58f, 0.42f, 0.66f, 0.55f, 0.58f);
                c.Ink(pass == 0 ? 0x24040Eu : 0xFFD75Au);
            }
        }

        // A cloud of curls, drawn out to one side
        private static void Cloud(Canvas c, float x, float y, float size, bool right)
        {
            float way = right ? 1f : -1f;
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.045f : 0f;
                c.Slant(x, y, size * way, 0f, 0f, size);
                c.Dot(-0.42f, 0.02f, 0.24f + g);
                c.Dot(-0.06f, -0.16f, 0.32f + g);
                c.Dot(0.34f, 0.02f, 0.24f + g);
                c.Brush(0.42f + g * 2f, 0.24f + g * 2f, g, -0.45f, 0.14f, 0.35f, 0.17f, 1.1f, 0.12f);
                c.Frame();
                if (pass == 0) c.Ink(0x24040E);
                else c.Ink((float px, float py, ref ArtColor color) =>
                {
                    color = Mix(0xFFF3DA, 0xF2B48C, Ramp(y - 0.35f * size, y + 0.35f * size, py));
                    return 1f;
                });
            }
            c.Slant(x, y, size * way, 0f, 0f, size);
            float[] curls = { -0.42f, 0.02f, 0.15f, -0.06f, -0.16f, 0.21f, 0.34f, 0.02f, 0.15f };
            for (int i = 0; i < curls.Length; i += 3)
            {
                const int Turns = 14;
                var at = new float[Turns * 2];
                for (int k = 0; k < Turns; k++)
                {
                    float a = 2.6f + k * 0.62f, far = curls[i + 2] * (1f - 0.85f * k / (Turns - 1f));
                    at[k * 2] = curls[i] + MathF.Cos(a) * far;
                    at[k * 2 + 1] = curls[i + 1] + MathF.Sin(a) * far;
                }
                c.Brush(0.02f, 0.06f, 0.03f, at);
            }
            c.Frame();
            c.Ink(0xB03A2C);
        }

        // ---- YETI --------------------------------------------------------------------------------------

        private static void YetiTop(Canvas c)
        {
            var rnd = new ArtRandom(83);
            c.Fade((0f, 0x0F7FD6), (1.8f, 0x25A7EA), (3.4f, 0x6BCBF2), (5f, 0xA5E0F5));
            // Cold light behind him
            for (int i = 0; i < 16; i++)
            {
                float a = (i + 0.5f) * MathF.PI / 8f;
                c.Poly(0.5f, 2f, 0.5f + MathF.Cos(a - 0.1f) * 3.6f, 2f + MathF.Sin(a - 0.1f) * 3.6f, 0.5f + MathF.Cos(a + 0.1f) * 3.6f, 2f + MathF.Sin(a + 0.1f) * 3.6f);
            }
            c.Ink(0xFFFFFF, 0.17f);
            for (int i = 0; i < 70; i++) c.Dot(rnd.Next(), rnd.Range(0f, 4.6f), rnd.Range(0.006f, 0.02f));
            c.Ink(0xFFFFFF, 0.9f);

            // The snow he stands in
            c.Outline(new[] { -0.1f, 4.4f, 0.2f, 4.3f, 0.5f, 4.36f, 0.8f, 4.28f, 1.1f, 4.38f }, new[] { 1.1f, 4.38f, 1.1f, 5.1f, -0.1f, 5.1f }, new[] { -0.1f, 5.1f, -0.1f, 4.4f });
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0xFFFFFF, 0xA9CDEE, Ramp(4.35f, 5f, y));
                return 1f;
            });

            const uint Rim = 0x14306B;
            float[] arm = { 0.3f, 1.86f, 0.1f, 1.72f, 0.09f, 1.3f, 0.13f, 0.98f, 0.33f, 0.98f, 0.36f, 1.3f, 0.42f, 1.7f };
            float[] body = { 0.5f, 1.32f, 0.72f, 1.4f, 0.87f, 1.7f, 0.9f, 2.1f, 0.88f, 2.5f, 0.93f, 3f, 0.92f, 3.6f, 0.86f, 4.1f, 0.84f, 4.36f, 0.66f, 4.37f, 0.5f, 4.28f, 0.34f, 4.37f, 0.16f, 4.36f, 0.14f, 4.1f, 0.08f, 3.6f, 0.07f, 3f, 0.12f, 2.5f, 0.1f, 2.1f, 0.13f, 1.7f, 0.28f, 1.4f };

            // Hands on the nose of the board, as if he hung from it
            for (int side = 0; side < 2; side++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float g = pass == 0 ? 0.035f : 0f;
                    if (side == 0) c.Frame();
                    else c.Slant(1f, 0f, -1f, 0f, 0f, 1f);
                    c.Ellipse(0.24f, 0.86f, 0.135f + g * 0.6f, 0.15f + g * 0.6f);
                    float[] fingers = { 0.13f, 0.76f, 0.1f, 0.6f, 0.215f, 0.72f, 0.205f, 0.52f, 0.3f, 0.73f, 0.315f, 0.56f, 0.35f, 0.88f, 0.44f, 0.78f };
                    for (int i = 0; i < fingers.Length; i += 4) c.Line(0.088f + g, fingers[i], fingers[i + 1], fingers[i + 2], fingers[i + 3]);
                    c.Frame();
                    c.Ink(pass == 0 ? Rim : 0x6A78E8u);
                    if (pass == 0) continue;
                    if (side == 1) c.Slant(1f, 0f, -1f, 0f, 0f, 1f);
                    c.Ellipse(0.24f, 0.87f, 0.075f, 0.07f);
                    for (int i = 0; i < fingers.Length; i += 4) c.Dot(fingers[i + 2], fingers[i + 3], 0.026f);
                    c.Frame();
                    c.Ink(0xA9B4FF);
                }
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int side = 0; side < 2; side++)
                {
                    if (side == 1) c.Slant(1f, 0f, -1f, 0f, 0f, 1f);
                    Fur(c, 0.07f, 0.2f, pass == 0 ? 0.017f : 0f, 1401, arm);
                    c.Frame();
                }
                if (pass == 0) c.Ink(Rim);
                else c.Ink((float x, float y, ref ArtColor color) =>
                {
                    color = Mix(0xF4FAFF, 0xA9CDF0, Ramp(1f, 1.9f, y));
                    return 1f;
                });
            }

            // Horns
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.035f : 0f;
                c.Brush(0.1f + g, 0.085f + g, 0.004f + g, 0.41f, 1.44f, 0.4f, 1.24f, 0.45f, 1.06f);
                c.Brush(0.1f + g, 0.085f + g, 0.004f + g, 0.59f, 1.44f, 0.6f, 1.24f, 0.55f, 1.06f);
                c.Ink(pass == 0 ? Rim : 0xFFD98Au);
            }
            for (int i = 0; i < 3; i++)
            {
                float y = 1.16f + i * 0.075f, half = 0.022f + i * 0.007f;
                c.Curve(0.011f, 0.405f - half + 0.012f - i * 0.004f, y, 0.41f, y + 0.014f, 0.405f + half + 0.012f, y);
                c.Curve(0.011f, 0.595f - half - 0.012f, y, 0.59f, y + 0.014f, 0.595f + half - 0.012f + i * 0.004f, y);
            }
            c.Ink(0xC98A3A);

            // Feet first, then the big furry rest of him over them
            for (int side = 0; side < 2; side++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    float g = pass == 0 ? 0.02f : 0f;
                    if (side == 1) c.Slant(1f, 0f, -1f, 0f, 0f, 1f);
                    c.Ellipse(0.28f, 4.47f, 0.19f + g, 0.13f + g);
                    for (int i = 0; i < 4; i++) c.Dot(0.135f + i * 0.095f, 4.58f + 0.018f * MathF.Sin(i * 1.05f), 0.055f + g);
                    c.Frame();
                    c.Ink(pass == 0 ? Rim : 0x6A78E8u);
                }
                if (side == 1) c.Slant(1f, 0f, -1f, 0f, 0f, 1f);
                for (int i = 0; i < 4; i++) c.Ellipse(0.135f + i * 0.095f, 4.605f + 0.018f * MathF.Sin(i * 1.05f), 0.026f, 0.02f);
                c.Frame();
                c.Ink(0xE8ECFF);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                Fur(c, 0.085f, 0.45f, pass == 0 ? 0.017f : 0f, 1411, body);
                if (pass == 0) c.Ink(Rim);
                else c.Ink((float x, float y, ref ArtColor color) =>
                {
                    float side = MathF.Abs(x - 0.5f) * 2f;
                    color = Mix(0xFFFFFF, 0x8FBCEA, 0.75f * Ramp(0.45f, 0.95f, side) + 0.35f * Ramp(3.2f, 4.4f, y));
                    return 1f;
                });
            }
            // Locks all over him, in rows
            for (int row = 0; row < 9; row++)
            {
                float y = 2.78f + row * 0.17f;
                for (int i = 0; i < 6; i++)
                {
                    float x = 0.17f + (i + 0.5f * (row & 1)) * 0.125f + rnd.Range(-0.015f, 0.015f);
                    c.Brush(0.004f, 0.02f, 0.004f, x - 0.04f, y, x - 0.015f, y + 0.055f, x, y + 0.085f);
                    c.Brush(0.004f, 0.016f, 0.004f, x + 0.035f, y + 0.005f, x + 0.015f, y + 0.05f, x, y + 0.085f);
                }
            }
            c.Ink(0x7FB0E4);

            YetiFace(c, Rim);
            YetiScarf(c, Rim);
        }

        // Somebody knitted it for him
        private static void YetiScarf(Canvas c, uint rim)
        {
            float[] end = { 0.6f, 2.8f, 0.8f, 2.76f, 0.86f, 3.1f, 0.84f, 3.42f, 0.62f, 3.46f, 0.64f, 3.1f }, round = { 0.02f, 2.6f, 0.26f, 2.72f, 0.5f, 2.76f, 0.74f, 2.72f, 0.98f, 2.6f };
            for (int part = 0; part < 2; part++)
            {
                for (int pass = 0; pass < 2; pass++)
                {
                    if (part == 0)
                    {
                        c.Poly(end);
                        for (int i = 0; i < 5; i++) c.Line(pass == 0 ? 0.052f : 0.022f, 0.64f + i * 0.046f, 3.45f - i * 0.008f, 0.632f + i * 0.049f, 3.55f - i * 0.006f);
                        if (pass == 0) c.Line(0.034f, end);
                    }
                    else c.Curve(pass == 0 ? 0.255f : 0.22f, round);
                    if (pass == 0)
                    {
                        c.Ink(rim);
                        continue;
                    }
                    bool hangs = part == 0;
                    c.Ink((float x, float y, ref ArtColor color) =>
                    {
                        // Red and cream, across it wherever it runs, with the ribs of the knitting along it
                        float along = hangs ? (y + 0.05f * x) * 4.6f : x * 4.6f + 0.35f * (y - 2.7f) * (x - 0.5f), rib = hangs ? x * 26f : (y + 0.55f * (x - 0.5f) * (x - 0.5f)) * 26f;
                        along -= MathF.Floor(along);
                        rib -= MathF.Floor(rib);
                        color = Mix(0xF0303A, 0xFFF1D8, Ramp(0.6f, 0.63f, along) * (1f - Ramp(0.97f, 1f, along)));
                        color = color.Scaled(0.8f + 0.24f * MathF.Sin(rib * MathF.PI));
                        return 1f;
                    });
                }
            }
        }

        private static void YetiFace(Canvas c, uint rim)
        {
            // Skin, with the fur of his brow and chin falling over it
            float[] skin = { 0.5f, 1.68f, 0.66f, 1.62f, 0.8f, 1.74f, 0.82f, 2.02f, 0.76f, 2.36f, 0.62f, 2.56f, 0.5f, 2.6f, 0.38f, 2.56f, 0.24f, 2.36f, 0.18f, 2.02f, 0.2f, 1.74f, 0.34f, 1.62f };
            c.Blob(skin);
            c.Ink(rim);
            c.Frame(0.5f * 0.05f, 2.1f * 0.05f, 0.95f);
            c.Blob(skin);
            c.Frame();
            c.Ink((float x, float y, ref ArtColor color) =>
            {
                color = Mix(0x7D8BF5, 0x5563D8, Ramp(1.7f, 2.5f, y));
                return 1f;
            });
            c.Ellipse(0.27f, 2.13f, 0.07f, 0.05f);
            c.Ellipse(0.73f, 2.13f, 0.07f, 0.05f);
            c.Ink(0xFF8FC0, 0.85f);

            // Eyes, one a little larger than the other
            float[] eyes = { 0.36f, 1.92f, 0.125f, 0.64f, 1.92f, 0.115f };
            for (int i = 0; i < 6; i += 3) c.Ellipse(eyes[i], eyes[i + 1], eyes[i + 2] + 0.018f, eyes[i + 2] * 1.12f + 0.018f);
            c.Ink(rim);
            for (int i = 0; i < 6; i += 3) c.Ellipse(eyes[i], eyes[i + 1], eyes[i + 2], eyes[i + 2] * 1.12f);
            c.Ink(0xFFFFFF);
            c.Ellipse(0.39f, 1.94f, 0.062f, 0.072f);
            c.Ellipse(0.61f, 1.94f, 0.06f, 0.07f);
            c.Ink(0xFF9A2E);
            c.Ellipse(0.395f, 1.94f, 0.036f, 0.046f);
            c.Ellipse(0.605f, 1.94f, 0.034f, 0.044f);
            c.Ink(0x10142C);
            c.Dot(0.378f, 1.915f, 0.016f);
            c.Dot(0.588f, 1.915f, 0.016f);
            c.Ink(0xFFFFFF);

            // Nose
            c.Blob(0.44f, 2.085f, 0.5f, 2.065f, 0.56f, 2.085f, 0.545f, 2.135f, 0.5f, 2.155f, 0.455f, 2.135f);
            c.Ink(rim);
            c.Ellipse(0.48f, 2.092f, 0.018f, 0.008f, -10f);
            c.Ink(0x9AA8FF);

            // The whole grin
            float[] mouth = { 0.27f, 2.22f, 0.38f, 2.235f, 0.5f, 2.24f, 0.62f, 2.235f, 0.73f, 2.22f };
            float[] chin = { 0.73f, 2.22f, 0.68f, 2.39f, 0.5f, 2.5f, 0.32f, 2.39f, 0.27f, 2.22f };
            c.Curve(0.04f, mouth);
            c.Curve(0.04f, chin);
            c.Outline(mouth, chin);
            c.Ink(rim);
            c.Outline(mouth, chin);
            c.Ink(0x8C1B46);
            c.Ellipse(0.5f, 2.44f, 0.1f, 0.055f);
            c.Ink(0xFF7C9A);
            for (int i = 0; i < 6; i++)
            {
                float x = 0.335f + i * 0.066f;
                c.Poly(x - 0.031f, 2.225f, x + 0.031f, 2.225f, x + 0.024f, 2.29f, x - 0.024f, 2.29f);
            }
            c.Poly(0.345f, 2.42f, 0.41f, 2.465f, 0.36f, 2.31f);
            c.Poly(0.655f, 2.42f, 0.59f, 2.465f, 0.64f, 2.31f);
            c.Ink(0xFFFFFF);

            // Brows of fur
            for (int pass = 0; pass < 2; pass++)
            {
                float g = pass == 0 ? 0.03f : 0f;
                for (int i = 0; i < 9; i++)
                {
                    float x = 0.2f + i * 0.075f, sag = 0.07f - 0.05f * MathF.Abs(i - 4) / 4f + 0.03f * Speck(i, 1, 1421);
                    c.Brush(0.09f + g, 0.075f + g, g, x, 1.6f, x + 0.01f, 1.68f, x + (i < 4 ? 0.03f : i > 4 ? -0.03f : 0f), 1.73f + sag);
                }
                c.Ink(pass == 0 ? rim : 0xFFFFFFu);
            }
            c.Blob(0.16f, 1.6f, 0.3f, 1.5f, 0.5f, 1.46f, 0.7f, 1.5f, 0.84f, 1.6f, 0.7f, 1.69f, 0.5f, 1.69f, 0.3f, 1.69f);
            c.Ink(0xFFFFFF);
            for (int i = 0; i < 5; i++) c.Brush(0.003f, 0.016f, 0.003f, 0.34f + i * 0.08f, 1.46f + 0.02f * (i & 1), 0.345f + i * 0.08f, 1.54f, 0.36f + i * 0.07f, 1.6f + 0.02f * (i & 1));
            c.Ink(0x7FB0E4);
        }
    }
}
