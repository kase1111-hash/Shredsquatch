using System;
using Shredsquatch.Art;

namespace Shredsquatch.Rendering
{
    /// <summary>
    /// The far mountains: three ranges one behind the other, each a ring of pointed peaks with spurs and gullies, snow on
    /// the tops and on the shelves and bare rock on the steep flanks. The farther a range, the more of the sky's haze lies
    /// over it, and mist fills the valleys between them. Every face has the light of the hour (SkyFacets): one side of
    /// a peak is in the sun and the other in the shade, and it changes sides through the day.
    ///
    /// Shapes and colours only, as plain data, like SkyDome. SkyBackdrop draws them behind the foothills (SkyFoothills).
    /// </summary>
    public static class SkyRanges
    {
        /// <summary>The ranges, the farthest and tallest first.</summary>
        public const int Layers = 3;

        /// <summary>Where a range's foot is, in degrees from the slope's horizon: out of sight in the haze.</summary>
        public const float Foot = -5f;

        /// <summary>No range is lower than this all the way round (degrees).</summary>
        public const float Lowest = 1.3f;

        /// <summary>No peak ahead of the rider stands higher than this (degrees).</summary>
        public const float HighestAhead = 8.7f;

        /// <summary>Points of the skyline from one peak to the next: the peak, two down, the saddle, two up.</summary>
        public const int PointsPerPeak = 6;

        private static readonly int[] Peaks = { 24, 30, 36 };

        // How much haze lies over each range where it is clearest, and how far up its mist reaches (degrees)
        private static readonly float[] Haze = { 0.56f, 0.46f, 0.34f };
        private static readonly float[] Mist = { 1.9f, 1.35f, 0.95f };

        // The farthest peaks ahead, left to right from azimuth -75 every 15 degrees: a low place on the left, where the sun
        // and the moon go down, and the highest of them a little to the right
        private static readonly float[] Ahead = { 5.6f, 6.9f, 8.1f, 5.4f, 4.7f, 6.2f, 8.5f, 5.9f, 7.7f, 6.4f, 5.2f };

        // The summit straight behind, and the peaks to either side of it
        private static readonly float[] Summit = { 17.5f, 12.2f, 9.0f };

        /// <summary>Bare rock and snow: the crags' and the snow's on the mountain itself.</summary>
        public static readonly SkyColor RockAlbedo = new SkyColor(0.36f, 0.36f, 0.43f);
        public static readonly SkyColor SnowAlbedo = new SkyColor(0.95f, 0.97f, 1.00f);

        #region Skyline

        /// <summary>The points of a ring's skyline, left to right from azimuth 0 on, the last one short of 360.</summary>
        public sealed class Skyline
        {
            public float[] Azimuth;
            public float[] Height;

            public int Count => Azimuth.Length;

            /// <summary>Degrees above the slope's horizon at an azimuth: straight from point to point.</summary>
            public float At(float azimuth)
            {
                azimuth %= 360f;
                if (azimuth < 0f) azimuth += 360f;

                int n = Azimuth.Length, low = 0, high = n - 1;
                if (azimuth < Azimuth[0]) low = high;
                else
                {
                    while (low < high)
                    {
                        int mid = (low + high + 1) >> 1;
                        if (Azimuth[mid] <= azimuth) low = mid;
                        else high = mid - 1;
                    }
                }

                int next = (low + 1) % n;
                float from = Azimuth[low], width = Azimuth[next] - from, off = azimuth - from;
                if (width <= 0f) width += 360f;
                if (off < 0f) off += 360f;
                return Height[low] + (Height[next] - Height[low]) * Math.Min(1f, off / width);
            }
        }

        /// <summary>
        /// A ring of that many pointed peaks, PointsPerPeak points for each: the peak itself, its shoulders and the saddle to
        /// the next. top and saddle give their heights by number and azimuth; stream is the ring's own dice. The first peak
        /// is about downhill, and the one by the number placed is exactly where its number puts it.
        /// </summary>
        internal static Skyline Ring(int peaks, Func<int, float, float> top, Func<int, float, float> saddle, uint stream, int placed = -1)
        {
            var line = new Skyline { Azimuth = new float[peaks * PointsPerPeak], Height = new float[peaks * PointsPerPeak] };
            float width = 360f / peaks;
            for (int p = 0; p < peaks; p++)
            {
                float peak = (p + Aside(p, placed, stream)) * width;
                float next = (p + 1 + Aside((p + 1) % peaks, placed, stream)) * width;
                float notch = peak + (next - peak) * (0.36f + 0.28f * SkyHash.Unit(p, stream + 1u));
                float up = top(p, peak), across = top((p + 1) % peaks, next), down = saddle(p, notch);
                down = Math.Min(down, 0.86f * Math.Min(up, across));

                Set(line, p, 0, peak, up);
                Set(line, p, 1, Mid(peak, notch, 0.30f, p, stream + 2u), Shoulder(up, down, 0.42f, p, stream + 3u));
                Set(line, p, 2, Mid(peak, notch, 0.66f, p, stream + 4u), Shoulder(up, down, 0.76f, p, stream + 5u));
                Set(line, p, 3, notch, down);
                Set(line, p, 4, Mid(notch, next, 0.36f, p, stream + 6u), Shoulder(across, down, 0.72f, p, stream + 7u));
                Set(line, p, 5, Mid(notch, next, 0.72f, p, stream + 8u), Shoulder(across, down, 0.40f, p, stream + 9u));
            }

            // Some of its points may stand before azimuth 0 or past 360: begin the ring at the first one that does not
            var turned = new Skyline { Azimuth = new float[line.Count], Height = new float[line.Count] };
            int first = 0;
            for (int i = 0; i < line.Count; i++)
            {
                line.Azimuth[i] = (line.Azimuth[i] % 360f + 360f) % 360f;
                if (line.Azimuth[i] < line.Azimuth[first]) first = i;
            }
            for (int i = 0; i < line.Count; i++)
            {
                turned.Azimuth[i] = line.Azimuth[(first + i) % line.Count];
                turned.Height[i] = line.Height[(first + i) % line.Count];
            }
            return turned;
        }

        // How far a peak stands from its place, of the way to the next
        private static float Aside(int peak, int placed, uint stream) => peak == placed ? 0f : 0.27f * SkyHash.Signed(peak, stream);

        private static void Set(Skyline line, int peak, int point, float azimuth, float height)
        {
            line.Azimuth[peak * PointsPerPeak + point] = azimuth;
            line.Height[peak * PointsPerPeak + point] = height;
        }

        private static float Mid(float a, float b, float t, int peak, uint stream) => a + (b - a) * (t + 0.09f * SkyHash.Signed(peak, stream));

        // down: how far from the peak's height to the saddle's
        private static float Shoulder(float peak, float saddle, float down, int index, uint stream)
        {
            return peak + (saddle - peak) * (down + 0.10f * SkyHash.Signed(index, stream));
        }

        /// <summary>
        /// Degrees a range's skyline stands above the slope's horizon at an azimuth (0 = downhill). Layer 0 is the farthest
        /// and tallest and carries the summit the run started from, straight back up the hill. The same every time.
        /// </summary>
        public static float Crest(int layer, float azimuthDegrees)
        {
            return Line(layer).At(azimuthDegrees);
        }

        private static readonly Skyline[] Lines = new Skyline[Layers];

        internal static Skyline Line(int layer)
        {
            layer = Math.Max(0, Math.Min(Layers - 1, layer));
            if (Lines[layer] == null)
            {
                uint stream = 100u + 20u * (uint)layer;
                Lines[layer] = layer == 0
                    ? Ring(Peaks[0], FarTop, FarSaddle, stream, Peaks[0] / 2)
                    : Ring(Peaks[layer], (p, a) => NearTop(layer, p), (p, a) => 1.4f + 0.9f * SkyHash.Unit(p, stream + 11u), stream);
            }
            return Lines[layer];
        }

        private static float FarTop(int peak, float azimuth)
        {
            // Ahead they are placed by hand, and behind the rider is the summit they come from, a peak over its own shoulders
            int side = (peak + Peaks[0] / 2) % Peaks[0] - Peaks[0] / 2, at = side + Ahead.Length / 2;
            if (at >= 0 && at < Ahead.Length) return Ahead[at];
            int behind = Peaks[0] / 2 - Math.Abs(side);
            return behind < Summit.Length ? Summit[behind] : 5.2f + 2.8f * SkyHash.Unit(peak, 90u);
        }

        private static float FarSaddle(int peak, float azimuth)
        {
            // Of the lower of the two peaks beside it: low, but on the summit's own ridge
            float lower = Math.Min(FarTop(peak, 0f), FarTop((peak + 1) % Peaks[0], 0f));
            bool summit = Math.Abs(Wrap(azimuth - 180f)) < 32f;
            return Math.Max(Lowest + 0.9f, (summit ? 0.80f : 0.38f + 0.22f * SkyHash.Unit(peak, 93u)) * lower);
        }

        private static float NearTop(int layer, int peak)
        {
            float u = SkyHash.Unit(peak, 91u + (uint)layer);
            return layer == 1 ? 3.0f + 2.7f * u : 2.3f + 2.1f * u;
        }

        #endregion

        #region Mesh

        /// <summary>All three ranges as one mesh, the farthest first. light: about half of the faces, for a phone.</summary>
        public static SkyFacets Build(bool light)
        {
            var facets = new SkyFacets();
            for (int layer = 0; layer < Layers; layer++)
            {
                AddRange(facets, Line(layer), light, new Style
                {
                    Haze = Haze[layer], Mist = Mist[layer], SnowLine = layer == 0 ? 2.6f : layer == 1 ? 2.3f : 2.1f, Stream = 200u + 20u * (uint)layer
                });
            }
            return facets;
        }

        internal struct Style
        {
            public float Haze;          // over it where it is clearest
            public float Mist;          // degrees up which the valley's mist thins out
            public float SnowLine;      // degrees above the horizon: mostly snow above it, mostly rock below
            public uint Stream;
        }

        // How far down each row of points lies, of a column's height from its crest to the haze line
        private static readonly float[] Rows = { 0f, 0.24f, 0.55f, 1f };
        private static readonly float[] RowsLight = { 0f, 0.42f, 1f };

        // The skyline points a light range is built on, of a peak's six
        private static readonly int[] LightPoints = { 0, 2, 3, 5 };

        /// <summary>
        /// One ring of peaks as faces. Every column of points leans out as it comes down, out farthest under a peak (a spur)
        /// and least under a saddle (a gully); the way each face looks follows from that, and with it its light.
        /// </summary>
        internal static void AddRange(SkyFacets facets, Skyline line, bool light, Style style)
        {
            float[] rows = light ? RowsLight : Rows;
            int columns = light ? line.Count / PointsPerPeak * LightPoints.Length : line.Count;

            // Three points of every column at a time are enough, but the ring closes on its first
            var points = new Vec3[(columns + 1) * rows.Length];
            var mist = new float[columns + 1];
            for (int c = 0; c <= columns; c++)
            {
                int k = c % columns;
                int i = light ? k / LightPoints.Length * PointsPerPeak + LightPoints[k % LightPoints.Length] : k;
                float azimuth = line.Azimuth[i] + (c == columns ? 360f : 0f), crest = line.Height[i];
                int next = (k + 1) % columns;
                int j = light ? next / LightPoints.Length * PointsPerPeak + LightPoints[next % LightPoints.Length] : next;
                float step = line.Azimuth[j] - line.Azimuth[i];
                if (step <= 0f) step += 360f;

                // The ring may have been turned to begin at any point of a peak: what a point is, its neighbours say
                float left = line.Height[(i + line.Count - 1) % line.Count], right = line.Height[(i + 1) % line.Count];
                float spur = crest > left && crest > right ? 1f : crest < left && crest < right ? -1f : 0.65f * SkyHash.Signed(i, style.Stream);
                mist[c] = style.Mist * (0.65f + 0.7f * SkyHash.Unit(i / 3, style.Stream + 1u));

                for (int r = 0; r < rows.Length; r++)
                {
                    float down = rows[r];
                    float wander = r == 0 || r == rows.Length - 1 ? 0f : 1f;
                    float height = crest * (1f - down - 0.10f * wander * SkyHash.Signed(i * 8 + r, style.Stream + 2u));
                    float drop = crest - height;
                    points[c * rows.Length + r] = new Vec3(
                        azimuth + wander * 0.42f * step * SkyHash.Signed(i * 8 + r, style.Stream + 3u),
                        height,
                        drop * (0.95f + 0.62f * spur + 0.22f * wander * SkyHash.Signed(i * 8 + r, style.Stream + 4u)));
                }
            }

            for (int c = 0; c < columns; c++)
            {
                int a = c * rows.Length, b = a + rows.Length;
                float line0 = style.SnowLine + 0.8f * SkyHash.Signed(c / 2, style.Stream + 5u);
                for (int r = 0; r < rows.Length - 1; r++)
                {
                    // The cell's cut runs the other way from one to the next, so no pattern shows
                    if (SkyHash.Unit(c * 8 + r, style.Stream + 6u) < 0.5f)
                    {
                        Facet(facets, points[a + r], points[b + r], points[b + r + 1], mist[c], line0, style, c * 16 + r * 2);
                        Facet(facets, points[a + r], points[b + r + 1], points[a + r + 1], mist[c], line0, style, c * 16 + r * 2 + 1);
                    }
                    else
                    {
                        Facet(facets, points[a + r], points[b + r], points[a + r + 1], mist[c], line0, style, c * 16 + r * 2);
                        Facet(facets, points[b + r], points[b + r + 1], points[a + r + 1], mist[c], line0, style, c * 16 + r * 2 + 1);
                    }
                }

                // Down out of sight, all haze
                AddFoot(facets, points[a].X, points[b].X);
            }
        }

        /// <summary>A strip of plain haze under the haze line, from one azimuth to another.</summary>
        internal static void AddFoot(SkyFacets facets, float from, float to)
        {
            int face = facets.AddFace(SnowAlbedo, from, 0f, 1f, 0f);
            int a = facets.Point(face, 0f, from, 1f), b = facets.Point(face, 0f, to, 1f);
            int c = facets.Point(face, Foot, to, 1f), d = facets.Point(face, Foot, from, 1f);
            facets.Triangle(a, b, c);
            facets.Triangle(a, c, d);
        }

        // x: azimuth, y: degrees above the horizon, z: how far out toward the rider, all in degrees
        private static void Facet(SkyFacets facets, Vec3 a, Vec3 b, Vec3 c, float mist, float snowLine, Style style, int index)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Z < 0f) normal = normal * -1f;
            normal = normal.Normalized();

            float height = (a.Y + b.Y + c.Y) / 3f;
            float snow = 0.5f + 0.8f * (height - snowLine) + 1.6f * (normal.Y - 0.52f) + 0.5f * SkyHash.Signed(index, style.Stream + 7u);
            snow = snow < 0.38f ? 0.04f : snow < 0.62f ? 0.5f : 1f;

            int face = facets.AddFace(SkyColor.Lerp(RockAlbedo, SnowAlbedo, snow), (a.X + b.X + c.X) / 3f, normal.X, normal.Y, normal.Z,
                snow * Smooth((height - 1.2f) / 2.5f));
            facets.Triangle(
                facets.Point(face, a.Y, a.X, HazeAt(a.Y, mist, style.Haze)),
                facets.Point(face, b.Y, b.X, HazeAt(b.Y, mist, style.Haze)),
                facets.Point(face, c.Y, c.X, HazeAt(c.Y, mist, style.Haze)));
        }

        /// <summary>How much haze lies over land that high above the horizon: all of it at the horizon, thinning out up the mist to least.</summary>
        public static float HazeAt(float above, float mist, float least)
        {
            if (above <= 0f) return 1f;
            float up = above / mist;
            return least + (1f - least) * MathF.Exp(-up * up);
        }

        #endregion

        private static float Wrap(float degrees)
        {
            degrees %= 360f;
            if (degrees > 180f) degrees -= 360f;
            if (degrees < -180f) degrees += 360f;
            return degrees;
        }

        private static float Smooth(float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return t * t * (3f - 2f * t);
        }
    }
}
