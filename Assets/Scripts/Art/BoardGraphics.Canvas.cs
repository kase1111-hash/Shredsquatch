using System;

namespace Shredsquatch.Art
{
    public static partial class BoardGraphics
    {
        /// <summary>The colour of a point of the board, and how much of it goes on (0 to 1).</summary>
        private delegate float Dye(float x, float y, ref ArtColor color);

        /// <summary>
        /// What the designs are painted on. A place on it is told in board widths from the picture's top left
        /// corner: x runs 0 to 1 across, y runs 0 (the nose) to 5 (the tail), whatever the size in pixels.
        /// Frame changes the units for a while, so that a motif can be drawn in numbers of its own.
        ///
        /// Painting takes two steps, like a stencil and a roller. Shapes (Blob, Brush, Ellipse...) open the
        /// stencil, smooth at the edges, and overlapping shapes do not add up; with Cutting on they close it
        /// again. Then Ink rolls one colour through it and the stencil is whole again.
        /// </summary>
        private sealed class Canvas
        {
            /// <summary>The length of the board in widths.</summary>
            public const float Length = 5f;

            // Lines a row of pixels is cut into when a filled shape's edges are smoothed
            private const int Cuts = 5;

            public readonly int W, H;

            /// <summary>Shapes take away from the stencil instead of adding to it.</summary>
            public bool Cutting;

            /// <summary>
            /// How far edges wander, in the frame's units, and over what distance: a hand with a knife or a
            /// dry brush instead of a ruler. 0 is exact.
            /// </summary>
            public float Rough, RoughEvery = 1f;

            /// <summary>
            /// Draw across the board's outline instead of the full rectangle: x 0 and 1 are its edges, which
            /// come in at the waist.
            /// </summary>
            public bool FollowEdge;

            private readonly byte[] _pixels;
            private readonly float[] _mask;
            private int _left, _top, _right, _bottom;       // the part of the stencil in use, right and bottom not included

            private float _ox, _oy, _xx, _xy, _yx, _yy, _unit;

            // The outline being built, in pixels
            private float[] _px = new float[256], _py = new float[256];
            private int _count;

            // Work space for filling: the edges by their first line, those crossing the current one, a row of cover
            private float[] _edgeX = new float[256], _edgeSlope = new float[256], _edgeFrom = new float[256], _edgeTo = new float[256];
            private int[] _edgeWay = new int[256], _order = new int[256];
            private float[] _keys = new float[256];
            private int[] _active = new int[64];
            private float[] _hitX = new float[64];
            private int[] _hitWay = new int[64];
            private readonly float[] _part, _whole;

            public Canvas(int w, int h)
            {
                W = w;
                H = h;
                _pixels = new byte[w * h * 4];
                _mask = new float[w * h];
                _part = new float[w + 2];
                _whole = new float[w + 2];
                Clean();
                Frame();
            }

            /// <summary>The finished picture: R, G, B, A, the bottom row first.</summary>
            public byte[] Pixels => _pixels;

            // ---- where things go ---------------------------------------------------------------------

            /// <summary>Back to board widths.</summary>
            public void Frame() => Frame(0f, 0f, 1f);

            /// <summary>
            /// From now on (0, 0) is at (x, y) of the board, one unit is size board widths, and the drawing is
            /// turned by degrees (clockwise) and flattened or stretched across by wide.
            /// </summary>
            public void Frame(float x, float y, float size, float degrees = 0f, float wide = 1f)
            {
                float a = degrees * MathF.PI / 180f, cos = MathF.Cos(a) * size, sin = MathF.Sin(a) * size;
                _ox = x;
                _oy = y;
                _xx = cos * wide;
                _xy = sin * wide;
                _yx = -sin;
                _yy = cos;
                _unit = size * MathF.Sqrt(MathF.Abs(wide)) * W;
            }

            /// <summary>A frame with leaning axes: one step across goes (ax, ay) board widths, one step down (dx, dy).</summary>
            public void Slant(float x, float y, float ax, float ay, float dx, float dy)
            {
                _ox = x;
                _oy = y;
                _xx = ax;
                _xy = ay;
                _yx = dx;
                _yy = dy;
                _unit = MathF.Sqrt(MathF.Abs(ax * dy - ay * dx)) * W;
            }

            private void Place(float x, float y, out float px, out float py)
            {
                float bx = _ox + x * _xx + y * _yx, by = _oy + x * _xy + y * _yy;
                if (FollowEdge) bx = 0.5f + (bx - 0.5f) * Sidecut(by);
                px = bx * W;
                py = by * H / Length;
            }

            // ---- the ground --------------------------------------------------------------------------

            /// <summary>Paints the whole board, point by point.</summary>
            public void Ground(Func<float, float, ArtColor> color)
            {
                for (int row = 0; row < H; row++)
                {
                    float y = (row + 0.5f) * Length / H;
                    int i = (H - 1 - row) * W * 4;
                    for (int col = 0; col < W; col++, i += 4) Put(i, color((col + 0.5f) / W, y), Dither(col, row));
                }
            }

            /// <summary>Paints the whole board in bands of colour down its length: a place (0 to 5) and its colour, again and again.</summary>
            public void Fade(params (float y, uint color)[] stops)
            {
                for (int row = 0; row < H; row++)
                {
                    ArtColor c = Between(stops, (row + 0.5f) * Length / H);
                    int i = (H - 1 - row) * W * 4;
                    for (int col = 0; col < W; col++, i += 4) Put(i, c, Dither(col, row));
                }
            }

            // Under half a step of colour either way, so that a long fade does not show steps
            private static float Dither(int col, int row) => 0.5f + 0.9f * (Speck(col, row, 71) - 0.5f);

            private void Put(int i, ArtColor c, float round)
            {
                _pixels[i] = Clip(c.R * 255f + round);
                _pixels[i + 1] = Clip(c.G * 255f + round);
                _pixels[i + 2] = Clip(c.B * 255f + round);
                _pixels[i + 3] = 255;
            }

            private static byte Clip(float v) => v <= 0f ? (byte)0 : v >= 255f ? (byte)255 : (byte)v;

            // ---- filled shapes -----------------------------------------------------------------------

            /// <summary>A shape with straight sides: x, y, x, y...</summary>
            public void Poly(params float[] at)
            {
                _count = 0;
                Corners(at, true);
                Fill();
            }

            /// <summary>A shape with a smooth outline through the points: x, y, x, y...</summary>
            public void Blob(params float[] at)
            {
                _count = 0;
                Smooth(at, true);
                Fill();
            }

            /// <summary>
            /// A shape of curves and corners: smooth runs of points joined at corners, where one run's last
            /// point and the next one's first are the same place.
            /// </summary>
            public void Outline(params float[][] runs)
            {
                _count = 0;
                foreach (float[] run in runs) Smooth(run, false);
                Fill();
            }

            public void Box(float x0, float y0, float x1, float y1) => Poly(x0, y0, x1, y0, x1, y1, x0, y1);

            public void Ellipse(float x, float y, float rx, float ry, float degrees = 0f)
            {
                _count = 0;
                float turn = degrees * MathF.PI / 180f, c = MathF.Cos(turn), s = MathF.Sin(turn);
                int steps = Steps(MathF.Max(MathF.Abs(rx), MathF.Abs(ry)) * 6.3f, 12);
                for (int i = 0; i < steps; i++)
                {
                    float a = i * 2f * MathF.PI / steps, ex = MathF.Cos(a) * rx, ey = MathF.Sin(a) * ry;
                    Add(x + ex * c - ey * s, y + ex * s + ey * c);
                }
                Fill();
            }

            public void Dot(float x, float y, float r) => Ellipse(x, y, r, r);

            private int Steps(float length, int least) => Math.Clamp((int)(length * _unit * (Rough > 0f ? 0.6f : 0.25f)), least, 160);

            private void Corners(float[] at, bool closed)
            {
                int n = at.Length / 2, last = closed ? n : n - 1;
                for (int i = 0; i < last; i++)
                {
                    int j = (i + 1) % n;
                    float x0 = at[i * 2], y0 = at[i * 2 + 1], x1 = at[j * 2], y1 = at[j * 2 + 1];
                    // A straight side is one step, unless something bends it
                    int steps = 1;
                    if (Rough > 0f || FollowEdge) steps = Steps(Apart(x0, y0, x1, y1), 1);
                    for (int s = 0; s < steps; s++)
                    {
                        float t = (float)s / steps;
                        Add(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t);
                    }
                }
                if (!closed) Add(at[at.Length - 2], at[at.Length - 1]);
            }

            // Through every point, with the direction of its neighbours
            private void Smooth(float[] at, bool closed)
            {
                int n = at.Length / 2;
                if (n < 3 && !closed)
                {
                    Corners(at, false);
                    return;
                }
                int last = closed ? n : n - 1;
                for (int i = 0; i < last; i++)
                {
                    int p = closed ? (i + n - 1) % n : Math.Max(i - 1, 0), a = i, b = (i + 1) % n, q = closed ? (i + 2) % n : Math.Min(i + 2, n - 1);
                    float ax = at[a * 2], ay = at[a * 2 + 1], bx = at[b * 2], by = at[b * 2 + 1];
                    float px = at[p * 2], py = at[p * 2 + 1], qx = at[q * 2], qy = at[q * 2 + 1], length = Apart(ax, ay, bx, by);
                    // By how far apart the points are, so that a short piece beside a long one does not bulge
                    float ku = length / MathF.Max(length + Apart(px, py, ax, ay), 1e-6f), kv = length / MathF.Max(length + Apart(bx, by, qx, qy), 1e-6f);
                    float ux = (bx - px) * ku, uy = (by - py) * ku, vx = (qx - ax) * kv, vy = (qy - ay) * kv;

                    int steps = Steps(length, 3);
                    for (int s = 0; s < steps; s++)
                    {
                        float t = (float)s / steps, t2 = t * t, t3 = t2 * t;
                        float h0 = 2f * t3 - 3f * t2 + 1f, h1 = t3 - 2f * t2 + t, h2 = 3f * t2 - 2f * t3, h3 = t3 - t2;
                        Add(h0 * ax + h1 * ux + h2 * bx + h3 * vx, h0 * ay + h1 * uy + h2 * by + h3 * vy);
                    }
                }
                if (!closed) Add(at[at.Length - 2], at[at.Length - 1]);
            }

            private static float Apart(float ax, float ay, float bx, float by) => MathF.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));

            private void Add(float x, float y)
            {
                if (Rough > 0f)
                {
                    float nx = x / RoughEvery, ny = y / RoughEvery;
                    x += (Noise(nx, ny, 11) + 0.5f * Noise(nx * 2.7f, ny * 2.7f, 12) - 0.75f) * 2f * Rough;
                    y += (Noise(nx, ny, 13) + 0.5f * Noise(nx * 2.7f, ny * 2.7f, 14) - 0.75f) * 2f * Rough;
                }
                if (_count == _px.Length)
                {
                    Array.Resize(ref _px, _count * 2);
                    Array.Resize(ref _py, _count * 2);
                }
                Place(x, y, out _px[_count], out _py[_count]);
                _count++;
            }

            // Opens the stencil inside the outline, by how much of each pixel is inside it
            private void Fill()
            {
                int edges = 0;
                float low = float.MaxValue, high = float.MinValue, near = float.MaxValue, far = float.MinValue;
                if (_edgeX.Length < _count)
                {
                    int size = _px.Length;
                    _edgeX = new float[size];
                    _edgeSlope = new float[size];
                    _edgeFrom = new float[size];
                    _edgeTo = new float[size];
                    _edgeWay = new int[size];
                    _order = new int[size];
                    _keys = new float[size];
                }
                for (int i = 0; i < _count; i++)
                {
                    int j = i + 1 == _count ? 0 : i + 1;
                    near = MathF.Min(near, _px[i]);
                    far = MathF.Max(far, _px[i]);
                    // In lines from here on, Cuts of them to a pixel, through their middles
                    float y0 = _py[i] * Cuts - 0.5f, y1 = _py[j] * Cuts - 0.5f;
                    low = MathF.Min(low, y0);
                    high = MathF.Max(high, y0);
                    if (y0 == y1) continue;

                    bool down = y1 > y0;
                    int a = down ? i : j, b = down ? j : i;
                    float from = down ? y0 : y1, to = down ? y1 : y0;
                    _edgeSlope[edges] = (_px[b] - _px[a]) / (to - from);
                    _edgeX[edges] = _px[a] - from * _edgeSlope[edges];
                    _edgeFrom[edges] = from;
                    _edgeTo[edges] = to;
                    _edgeWay[edges] = down ? 1 : -1;
                    _order[edges] = edges;
                    _keys[edges] = from;
                    edges++;
                }
                int top = Math.Max(0, (int)MathF.Floor((low + 0.5f) / Cuts)), bottom = Math.Min(H - 1, (int)MathF.Floor((high + 0.5f) / Cuts));
                int left = Math.Max(0, (int)MathF.Floor(near)), right = Math.Min(W - 1, (int)MathF.Floor(far));
                if (edges == 0 || top > bottom || left > right) return;

                Array.Sort(_keys, _order, 0, edges);
                Touch(left, top, right, bottom);

                int next = 0, live = 0;
                for (int row = top; row <= bottom; row++)
                {
                    for (int cut = 0; cut < Cuts; cut++)
                    {
                        float line = row * Cuts + cut;
                        while (next < edges && _keys[next] <= line)
                        {
                            if (live == _active.Length)
                            {
                                Array.Resize(ref _active, live * 2);
                                Array.Resize(ref _hitX, live * 2);
                                Array.Resize(ref _hitWay, live * 2);
                            }
                            _active[live++] = _order[next++];
                        }
                        // Where the outline crosses this line, left to right
                        int hits = 0;
                        for (int k = 0; k < live; k++)
                        {
                            int e = _active[k];
                            if (_edgeTo[e] <= line)
                            {
                                _active[k--] = _active[--live];
                                continue;
                            }
                            float x = _edgeX[e] + line * _edgeSlope[e];
                            int at = hits++;
                            while (at > 0 && _hitX[at - 1] > x)
                            {
                                _hitX[at] = _hitX[at - 1];
                                _hitWay[at] = _hitWay[at - 1];
                                at--;
                            }
                            _hitX[at] = x;
                            _hitWay[at] = _edgeWay[e];
                        }
                        int turns = 0;
                        for (int k = 0; k + 1 < hits; k++)
                        {
                            turns += _hitWay[k];
                            if (turns != 0) Span(_hitX[k], _hitX[k + 1]);
                        }
                    }
                    EndRow(row, left, right);
                }
            }

            private void Span(float from, float to)
            {
                from = Math.Clamp(from, 0f, W);
                to = Math.Clamp(to, 0f, W);
                if (to <= from) return;

                int a = (int)from, b = (int)to;
                if (a == b)
                {
                    _part[a] += to - from;
                    return;
                }
                _part[a] += a + 1 - from;
                _part[b] += to - b;
                _whole[a + 1] += 1f;
                _whole[b] -= 1f;
            }

            private void EndRow(int row, int left, int right)
            {
                float run = 0f;
                int at = row * W;
                for (int x = left; x <= right; x++)
                {
                    run += _whole[x];
                    float cover = (_part[x] + run) * (1f / Cuts);
                    _part[x] = 0f;
                    _whole[x] = 0f;
                    if (cover > 0f) Open(at + x, cover > 1f ? 1f : cover);
                }
                _part[right + 1] = 0f;
                _whole[right + 1] = 0f;
            }

            private void Open(int i, float cover)
            {
                if (Cutting)
                {
                    if (_mask[i] > 1f - cover) _mask[i] = 1f - cover;
                }
                else if (cover > _mask[i]) _mask[i] = cover;
            }

            // ---- strokes -----------------------------------------------------------------------------

            /// <summary>A line of one width through the points, with corners: x, y, x, y...</summary>
            public void Line(float width, params float[] at)
            {
                _count = 0;
                Corners(at, false);
                Draw(width, width, width);
            }

            /// <summary>A smooth line of one width through the points.</summary>
            public void Curve(float width, params float[] at) => Brush(width, width, width, at);

            /// <summary>A smooth stroke through the points: its width where it starts, in the middle and where it ends.</summary>
            public void Brush(float start, float middle, float end, params float[] at)
            {
                _count = 0;
                Smooth(at, false);
                Draw(start, middle, end);
            }

            /// <summary>The line round an ellipse from one angle to another (0 is right, 90 is down).</summary>
            public void Arc(float width, float x, float y, float rx, float ry, float from = 0f, float to = 360f)
            {
                _count = 0;
                float a0 = from * MathF.PI / 180f, sweep = (to - from) * MathF.PI / 180f;
                int steps = Steps(MathF.Max(rx, ry) * MathF.Abs(sweep), 10);
                for (int i = 0; i <= steps; i++)
                {
                    float a = a0 + sweep * i / steps;
                    Add(x + MathF.Cos(a) * rx, y + MathF.Sin(a) * ry);
                }
                Draw(width, width, width);
            }

            private void Draw(float start, float middle, float end)
            {
                float half = _unit * 0.5f, r0 = start * half;
                int from = 0;
                for (int i = 1; i < _count; i++)
                {
                    float r1 = Width((float)i / (_count - 1), start, middle, end) * half, dx = _px[i] - _px[from], dy = _py[i] - _py[from];
                    // A broad stroke does not need every point: the pieces would lie on top of each other
                    float least = MathF.Min(r0, r1) * 0.6f;
                    if (i < _count - 1 && dx * dx + dy * dy < least * least) continue;
                    Stick(_px[from], _py[from], r0, _px[i], _py[i], r1);
                    from = i;
                    r0 = r1;
                }
            }

            private static float Width(float t, float start, float middle, float end)
            {
                return t < 0.5f ? start + (middle - start) * MathF.Sin(t * MathF.PI) : end + (middle - end) * MathF.Sin(t * MathF.PI);
            }

            // One straight piece of a stroke with round ends
            private void Stick(float x0, float y0, float r0, float x1, float y1, float r1)
            {
                float reach = MathF.Max(MathF.Max(r0, r1), 0.5f) + 0.5f;
                int top = Math.Max(0, (int)MathF.Floor(MathF.Min(y0, y1) - reach)), bottom = Math.Min(H - 1, (int)MathF.Ceiling(MathF.Max(y0, y1) + reach));
                float dx = x1 - x0, dy = y1 - y0, lengthSq = dx * dx + dy * dy, over = lengthSq > 1e-9f ? 1f / lengthSq : 0f;
                for (int row = top; row <= bottom; row++)
                {
                    // The stretch of the piece this row can see, and what is within reach of it
                    float y = row + 0.5f, ta = 0f, tb = 1f;
                    if (MathF.Abs(dy) > 1e-4f)
                    {
                        ta = (y - reach - y0) / dy;
                        tb = (y + reach - y0) / dy;
                        if (ta > tb) (ta, tb) = (tb, ta);
                        ta = MathF.Max(ta, 0f);
                        tb = MathF.Min(tb, 1f);
                        if (ta > tb) continue;
                    }
                    float xa = x0 + dx * ta, xb = x0 + dx * tb;
                    if (xa > xb) (xa, xb) = (xb, xa);
                    int left = Math.Max(0, (int)MathF.Floor(xa - reach)), right = Math.Min(W - 1, (int)MathF.Ceiling(xb + reach));
                    if (left > right) continue;

                    Touch(left, row, right, row);
                    for (int col = left; col <= right; col++)
                    {
                        // Pieces of a broad stroke lie half on top of each other
                        if (!Cutting && _mask[row * W + col] >= 1f) continue;
                        float x = col + 0.5f, t = Math.Clamp(((x - x0) * dx + (y - y0) * dy) * over, 0f, 1f);
                        float ex = x - x0 - dx * t, ey = y - y0 - dy * t, r = r0 + (r1 - r0) * t;
                        float far = ex * ex + ey * ey;
                        if (r > 0.5f && far <= (r - 0.5f) * (r - 0.5f))
                        {
                            Open(row * W + col, 1f);
                            continue;
                        }
                        // A line thinner than a pixel stays a pixel wide and gets fainter instead
                        float thin = 1f;
                        if (r < 0.5f)
                        {
                            thin = 2f * r;
                            r = 0.5f;
                        }
                        float cover = r + 0.5f - MathF.Sqrt(far);
                        if (cover > 0f) Open(row * W + col, MathF.Min(cover, 1f) * thin);
                    }
                }
            }

            // ---- the roller --------------------------------------------------------------------------

            /// <summary>Paints one colour through the stencil and closes it again.</summary>
            public void Ink(ArtColor color, float strength = 1f)
            {
                for (int row = _top; row < _bottom; row++)
                {
                    int m = row * W + _left, i = ((H - 1 - row) * W + _left) * 4;
                    for (int col = _left; col < _right; col++, m++, i += 4)
                    {
                        float a = _mask[m];
                        if (a <= 0f) continue;
                        _mask[m] = 0f;
                        Blend(i, color, a * strength);
                    }
                }
                Clean();
            }

            public void Ink(uint rgb, float strength = 1f) => Ink(Hex(rgb), strength);

            /// <summary>Paints through the stencil with a colour of its own for every point (in board widths).</summary>
            public void Ink(Dye dye)
            {
                for (int row = _top; row < _bottom; row++)
                {
                    float y = (row + 0.5f) * Length / H;
                    int m = row * W + _left, i = ((H - 1 - row) * W + _left) * 4;
                    for (int col = _left; col < _right; col++, m++, i += 4)
                    {
                        float a = _mask[m];
                        if (a <= 0f) continue;
                        _mask[m] = 0f;
                        ArtColor c = default;
                        a *= dye((col + 0.5f) / W, y, ref c);
                        Blend(i, c, a);
                    }
                }
                Clean();
            }

            /// <summary>
            /// A soft layer over the whole board in one colour, as strong as the place says. It is worked out
            /// every few pixels and drawn out between them: only for things without fine detail.
            /// </summary>
            public void Wash(uint rgb, Func<float, float, float> strength)
            {
                int step = Math.Max(1, W / 64), across = W / step + 2, down = H / step + 2;
                var at = new float[across * down];
                for (int j = 0; j < down; j++)
                {
                    for (int i = 0; i < across; i++) at[j * across + i] = strength(((float)i * step + 0.5f) / W, ((float)j * step + 0.5f) * Length / H);
                }
                ArtColor color = Hex(rgb);
                float part = 1f / step;
                for (int row = 0; row < H; row++)
                {
                    int j = row / step, i = (H - 1 - row) * W * 4;
                    float ty = (row - j * step) * part;
                    for (int col = 0; col < W; col += step)
                    {
                        int k = j * across + col / step;
                        float a = at[k] + (at[k + across] - at[k]) * ty, b = at[k + 1] + (at[k + across + 1] - at[k + 1]) * ty, slope = (b - a) * part;
                        int last = Math.Min(col + step, W);
                        for (int x = col; x < last; x++, i += 4, a += slope) Blend(i, color, a, Dither(x, row));
                    }
                }
            }

            /// <summary>Opens the whole stencil: with Ink(Dye) for a layer all over the board.</summary>
            public void All()
            {
                Touch(0, 0, W - 1, H - 1);
                Array.Fill(_mask, 1f);
            }

            private void Blend(int i, ArtColor c, float a, float round = 0.5f)
            {
                if (a <= 0.002f) return;
                if (a > 1f) a = 1f;
                float keep = 1f - a;
                a *= 255f;
                _pixels[i] = Clip(_pixels[i] * keep + c.R * a + round);
                _pixels[i + 1] = Clip(_pixels[i + 1] * keep + c.G * a + round);
                _pixels[i + 2] = Clip(_pixels[i + 2] * keep + c.B * a + round);
            }

            private void Touch(int left, int top, int right, int bottom)
            {
                if (left < _left) _left = left;
                if (top < _top) _top = top;
                if (right >= _right) _right = right + 1;
                if (bottom >= _bottom) _bottom = bottom + 1;
            }

            private void Clean()
            {
                _left = W;
                _top = H;
                _right = 0;
                _bottom = 0;
            }
        }

        // ---- colours and chance ----------------------------------------------------------------------

        private static ArtColor Hex(uint rgb)
        {
            const float Part = 1f / 255f;
            return new ArtColor(((rgb >> 16) & 255) * Part, ((rgb >> 8) & 255) * Part, (rgb & 255) * Part);
        }

        private static ArtColor Mix(ArtColor a, ArtColor b, float t) => ArtColor.Lerp(a, b, Math.Clamp(t, 0f, 1f));

        private static ArtColor Mix(uint a, uint b, float t) => Mix(Hex(a), Hex(b), t);

        private static ArtColor Between((float y, uint color)[] stops, float y)
        {
            int k = 1;
            while (k < stops.Length - 1 && y > stops[k].y) k++;
            return Mix(stops[k - 1].color, stops[k].color, (y - stops[k - 1].y) / (stops[k].y - stops[k - 1].y));
        }

        /// <summary>0 below a, 1 above b, smooth between.</summary>
        private static float Ramp(float a, float b, float v)
        {
            float t = Math.Clamp((v - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        // How wide the board is at a place along it (0 to 5), of its full width: it is slimmest between the
        // feet. The round ends do not count, or a drawing would be squeezed to a point there.
        private static float Sidecut(float y)
        {
            float z = MathF.Min(MathF.Abs(y - 0.5f * Canvas.Length), 2f) / Canvas.Length * RiderProportions.BoardLength;
            return BoardArt.HalfWidth(z) / (0.5f * RiderProportions.BoardWidth);
        }

        // A number from 0 to 1 that belongs to a whole-numbered place
        private static float Speck(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h = (h ^ (h >> 15)) * 2654435761u;
                return ((h ^ (h >> 16)) >> 8) * (1f / 16777216f);
            }
        }

        // Soft noise, 0 to 1, with a bump about every unit
        private static float Noise(float x, float y, int seed)
        {
            int ix = (int)x, iy = (int)y;
            if (x < ix) ix--;
            if (y < iy) iy--;
            float tx = x - ix, ty = y - iy;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float a = Speck(ix, iy, seed), b = Speck(ix + 1, iy, seed), c = Speck(ix, iy + 1, seed), d = Speck(ix + 1, iy + 1, seed);
            return a + (b - a) * tx + (c - a + (a - b - c + d) * tx) * ty;
        }

        // Noise on noise, each layer finer and fainter
        private static float Clouds(float x, float y, int seed, int layers)
        {
            float sum = 0f, all = 0f, part = 1f;
            for (int i = 0; i < layers; i++)
            {
                sum += part * Noise(x, y, seed + i);
                all += part;
                part *= 0.5f;
                x = x * 2.03f + 7.1f;
                y = y * 2.03f + 3.7f;
            }
            return sum / all;
        }
    }
}
