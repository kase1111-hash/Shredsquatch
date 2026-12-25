using System;
using System.Collections.Generic;
using System.Text;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The game's name in letters of its own: fat slabs of rust-coloured hair with the night's snow on them, a
    /// pair of eyes in the hollow of the Q and a foot where its tail should be. One drawing of flat shapes, laid
    /// one over the other, for everything that shows it: Paint makes the menu's picture of it at any size, and
    /// ToSvg the play page's. Engine-free, and the same every time it is asked for.
    /// </summary>
    public static partial class TitleArt
    {
        public const string Word = "SHREDSQUATCH";

        /// <summary>The drawing's own units. A picture of it keeps this shape: eight times as wide as it is high.</summary>
        public const int Width = 2048;
        public const int Height = 256;
        public const float Aspect = (float)Width / Height;

        /// <summary>
        /// Closed lines filled together in one colour, or in two that run into each other down the picture.
        /// Where lines of a layer lie over each other they are one shape; a line that runs the other way round is a hole.
        /// </summary>
        public sealed class Layer
        {
            public string Name;
            public ArtColor Top;
            public ArtColor Bottom;
            public float Alpha = 1f;

            /// <summary>Where the first colour ends and the second is reached, down from the picture's top.</summary>
            public float TopY;
            public float BottomY = Height;

            /// <summary>Set, this layer is all of that one's lines again, moved so far: its shadow.</summary>
            public Layer Of;
            public float Right;
            public float Down;

            /// <summary>Each x and y by turns, x to the right and y down.</summary>
            public readonly List<float[]> Lines = new List<float[]>();

            public ArtColor ColorAt(float y)
            {
                if (BottomY <= TopY) return Top;
                float t = (y - TopY) / (BottomY - TopY);
                return ArtColor.Lerp(Top, Bottom, t < 0f ? 0f : t > 1f ? 1f : t);
            }

            /// <summary>What to fill: its own lines, or the other layer's.</summary>
            public List<float[]> Shape => Of != null ? Of.Lines : Lines;

            internal bool IsPlain => Top.R == Bottom.R && Top.G == Bottom.G && Top.B == Bottom.B;
        }

        // Lines a pixel's row is covered by
        private const int SubRows = 5;

        /// <summary>
        /// The letters at this size: RGBA, 8 bits a channel, clear round them. Rows run from the bottom up, the
        /// order a texture takes them in, or from the top down for a picture file.
        /// </summary>
        public static byte[] Paint(int width, int height, bool topDown = false)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

            List<Layer> layers = Layers();
            var scans = new Scan[layers.Count];
            for (int i = 0; i < scans.Length; i++) scans[i] = new Scan(layers[i], (float)width / Width, (float)height / Height, height);

            var pixels = new byte[width * height * 4];
            var cover = new float[width];
            var row = new float[width * 4];
            float down = (float)Height / height;

            // Row by row with every layer at once, so that there is never more than a row of it in floats
            for (int y = 0; y < height; y++)
            {
                Array.Clear(row, 0, row.Length);
                for (int i = 0; i < scans.Length; i++)
                {
                    if (!scans[i].Cover(y, cover, out int from, out int to)) continue;

                    ArtColor color = layers[i].ColorAt((y + 0.5f) * down);
                    float alpha = layers[i].Alpha;
                    for (int x = from; x < to; x++)
                    {
                        float a = Math.Min(1f, cover[x]) * alpha;
                        cover[x] = 0f;
                        if (a <= 0f) continue;

                        int at = x * 4;
                        float keep = 1f - a;
                        row[at] = row[at] * keep + color.R * a;
                        row[at + 1] = row[at + 1] * keep + color.G * a;
                        row[at + 2] = row[at + 2] * keep + color.B * a;
                        row[at + 3] = row[at + 3] * keep + a;
                    }
                }

                int o = (topDown ? y : height - 1 - y) * width * 4;
                for (int x = 0; x < row.Length; x += 4, o += 4)
                {
                    float a = row[x + 3];
                    // A clear pixel has the colour of the rim beside it, so that filtering draws no fringe
                    float over = a > 0f ? 1f / a : 0f;
                    pixels[o] = ToByte(a > 0f ? row[x] * over : Rim.R);
                    pixels[o + 1] = ToByte(a > 0f ? row[x + 1] * over : Rim.G);
                    pixels[o + 2] = ToByte(a > 0f ? row[x + 2] * over : Rim.B);
                    pixels[o + 3] = ToByte(a);
                }
            }
            return pixels;
        }

        /// <summary>
        /// The same shapes as a picture for a web page: one svg element with a viewBox and no size of its own,
        /// nothing loaded from anywhere. The page says what it is to those who cannot see it.
        /// </summary>
        public static string ToSvg()
        {
            List<Layer> layers = Layers();
            var svg = new StringBuilder(64 * 1024);
            svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 ").Append(Width).Append(' ').Append(Height)
                .Append("\" aria-hidden=\"true\" focusable=\"false\">");

            svg.Append("<defs>");
            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                if (layer.IsPlain) continue;
                svg.Append("<linearGradient id=\"squatch").Append(i).Append("\" gradientUnits=\"userSpaceOnUse\" x1=\"0\" x2=\"0\" y1=\"")
                    .Append((int)layer.TopY).Append("\" y2=\"").Append((int)layer.BottomY).Append("\"><stop stop-color=\"").Append(Hex(layer.Top))
                    .Append("\"/><stop offset=\"1\" stop-color=\"").Append(Hex(layer.Bottom)).Append("\"/></linearGradient>");
            }
            svg.Append("</defs>");

            for (int i = 0; i < layers.Count; i++)
            {
                Layer layer = layers[i];
                // A shadow lies before what throws it, and only names it
                if (layer.Of != null) svg.Append("<use href=\"#squatch").Append(layers.IndexOf(layer.Of)).Append("s\" x=\"").Append((int)layer.Right).Append("\" y=\"").Append((int)layer.Down).Append('"');
                else svg.Append("<path");
                if (layers.Exists(other => other.Of == layer)) svg.Append(" id=\"squatch").Append(i).Append("s\"");
                if (layer.Of == null)
                {
                    svg.Append(" fill=\"");
                    if (layer.IsPlain) svg.Append(Hex(layer.Top));
                    else svg.Append("url(#squatch").Append(i).Append(')');
                    svg.Append('"');
                }
                if (layer.Alpha < 1f) svg.Append(" opacity=\".").Append(((int)(layer.Alpha * 100f + 0.5f)).ToString("00")).Append('"');
                if (layer.Of != null)
                {
                    svg.Append("/>");
                    continue;
                }
                svg.Append(" d=\"");

                // Whole units, each point told from the one before it: a hair is some twenty letters
                int fromX = 0, fromY = 0;
                foreach (float[] line in layer.Lines)
                {
                    int x = Round(line[0]), y = Round(line[1]);
                    svg.Append('m');
                    Append(svg, x - fromX, true);
                    Append(svg, y - fromY, false);
                    fromX = x;
                    fromY = y;
                    int startX = x, startY = y;
                    for (int k = 2; k < line.Length; k += 2)
                    {
                        x = Round(line[k]);
                        y = Round(line[k + 1]);
                        if (x == fromX && y == fromY) continue;
                        Append(svg, x - fromX, false);
                        Append(svg, y - fromY, false);
                        fromX = x;
                        fromY = y;
                    }
                    svg.Append('z');
                    fromX = startX;
                    fromY = startY;
                }
                svg.Append("\"/>");
            }
            return svg.Append("</svg>").ToString();
        }

        private static void Append(StringBuilder svg, int number, bool first)
        {
            // A minus sign parts two numbers by itself
            if (!first && number >= 0) svg.Append(' ');
            svg.Append(number);
        }

        private static string Hex(ArtColor color)
        {
            return "#" + ToByte(color.R).ToString("x2") + ToByte(color.G).ToString("x2") + ToByte(color.B).ToString("x2");
        }

        private static int Round(float value) => (int)Math.Floor(value + 0.5f);

        private static byte ToByte(float value)
        {
            return value <= 0f ? (byte)0 : value >= 1f ? (byte)255 : (byte)(value * 255f + 0.5f);
        }

        /// <summary>One layer on its way down the picture: its edges by where they begin, and those the row crosses.</summary>
        private sealed class Scan
        {
            private struct Edge
            {
                public float X, Y, Bottom, Slope;
                public int Way;
            }

            private readonly Edge[] _edges;
            private readonly List<int> _live = new List<int>();
            private readonly float _bottom;
            private float[] _at = new float[64];
            private int[] _way = new int[64];
            private int _next;

            public Scan(Layer layer, float across, float down, int rows)
            {
                var edges = new List<Edge>();
                foreach (float[] line in layer.Shape)
                {
                    int n = line.Length / 2;
                    for (int i = 0; i < n; i++)
                    {
                        int j = (i + 1) % n;
                        float ax = (line[2 * i] + layer.Right) * across, ay = (line[2 * i + 1] + layer.Down) * down;
                        float bx = (line[2 * j] + layer.Right) * across, by = (line[2 * j + 1] + layer.Down) * down;
                        if (ay == by) continue;
                        bool falls = by > ay;
                        var edge = new Edge { Slope = (bx - ax) / (by - ay), Way = falls ? 1 : -1 };
                        edge.X = falls ? ax : bx;
                        edge.Y = falls ? ay : by;
                        edge.Bottom = falls ? by : ay;
                        if (edge.Y >= rows || edge.Bottom <= 0f) continue;
                        edges.Add(edge);
                        _bottom = Math.Max(_bottom, edge.Bottom);
                    }
                }
                edges.Sort((a, b) => a.Y.CompareTo(b.Y));
                _edges = edges.ToArray();
            }

            /// <summary>
            /// Adds how much of each pixel of row y the layer covers, and says which pixels it touched. The rows
            /// have to be asked for in order.
            /// </summary>
            public bool Cover(int y, float[] cover, out int from, out int to)
            {
                from = cover.Length;
                to = 0;
                if (y >= _bottom || (_live.Count == 0 && (_next >= _edges.Length || _edges[_next].Y >= y + 1f))) return false;

                for (int s = 0; s < SubRows; s++)
                {
                    float at = y + (s + 0.5f) / SubRows;
                    while (_next < _edges.Length && _edges[_next].Y <= at) _live.Add(_next++);

                    int n = 0;
                    for (int i = _live.Count - 1; i >= 0; i--)
                    {
                        Edge edge = _edges[_live[i]];
                        if (edge.Bottom <= at)
                        {
                            _live[i] = _live[_live.Count - 1];
                            _live.RemoveAt(_live.Count - 1);
                            continue;
                        }
                        if (n == _at.Length)
                        {
                            Array.Resize(ref _at, n * 2);
                            Array.Resize(ref _way, n * 2);
                        }
                        _at[n] = edge.X + (at - edge.Y) * edge.Slope;
                        _way[n++] = edge.Way;
                    }
                    Array.Sort(_at, _way, 0, n);

                    int inside = 0;
                    for (int i = 0; i < n - 1; i++)
                    {
                        inside += _way[i];
                        if (inside != 0) Span(_at[i], _at[i + 1], cover, ref from, ref to);
                    }
                }
                return to > from;
            }

            private static void Span(float left, float right, float[] cover, ref int from, ref int to)
            {
                left = Math.Max(0f, left);
                right = Math.Min(cover.Length, right);
                if (right <= left) return;

                int first = (int)left, last = Math.Min(cover.Length - 1, (int)right);
                from = Math.Min(from, first);
                to = Math.Max(to, last + 1);
                const float part = 1f / SubRows;
                if (first == last)
                {
                    cover[first] += (right - left) * part;
                    return;
                }
                cover[first] += (first + 1 - left) * part;
                for (int x = first + 1; x < last; x++) cover[x] += part;
                cover[last] += (right - last) * part;
            }
        }
    }
}
