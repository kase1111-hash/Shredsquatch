using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Three things that real mountains have, to be seen and ridden past and never into: the cornice, a curl of snow that the wind from the left has built out
    /// along the lip of each of the couloir's left walls; and the loose stones on the scree at the foot of those walls (ScreeLayout) and on the moraine
    /// where the glacier ends (MoraineLayout). The grey of the gravel under them is the ground's own (GroundTint), so a board never rides under a drawn skin:
    /// only against the wall itself, where no board gets to, is it heaped up.
    /// Everything here follows from the seed and the place on the course, so two chunks draw one thing between them. In a chunk's own space. Engine-free.
    /// </summary>
    public static class MountainTermArt
    {
        /// <summary>Part names. The snow is the terrain's own.</summary>
        public const string SnowPart = GroundScatter.SnowPart, ShadePart = "CorniceShade", StonePart = "LooseStone", BrownPart = "LooseStoneBrown", GravelPart = "LooseGravel";

        public const int SaltMountainTermStone = 790, SaltMountainTermEdge = 791;

        /// <summary>The cornice hangs along this stretch of a couloir's left walls, metres down from its top, or along what tunnels leave of it, if that is no shorter than CorniceLeast.</summary>
        public const double CorniceFrom = 260, CorniceTo = 440, CorniceLeast = 48;

        /// <summary>Its nose stands this far out over the gully (m) at least and at most, and it runs out to nothing over so many metres at both ends.</summary>
        public const double LeastReach = 1.5, MostReach = 2.4, CorniceEnds = 8;

        /// <summary>Metres between two of its sections, and on light settings.</summary>
        public const double CorniceStep = 4, CorniceStepLight = 8;

        /// <summary>Stones on one fan of scree, and how big they are across (m): small at the wall, big at the bottom, where the big ones roll to.</summary>
        public const int ScreeStones = 280, ScreeStonesLight = 60;
        public const double SmallestScree = 0.22, BiggestScree = 0.45;

        /// <summary>
        /// The scree is heaped so high against the wall (m), where no snow has drifted (ScreeLayout.DriftShare). From HeapFrom the heap falls away, fast as far as
        /// HeapBrow and then slowly, to the snow HeapOut from the foot's line: high only behind the smooth wall (CouloirFaces.Guide), and where a board gets to it no
        /// more than a hand or two of loose gravel to plough through.
        /// </summary>
        public const double HeapHigh = 1.4, HeapFrom = 0.6, HeapBrow = 1.6, HeapOut = 5.6;

        // How much of its height it still has at the brow
        private const double BrowShare = 0.25;

        /// <summary>Metres between two rows of the heap's faces along the wall, and on light settings.</summary>
        public const double HeapStep = 0.9, HeapStepLight = 2.25;

        // Where across the heap its faces meet (m out from the foot's line)
        private static readonly double[] HeapRows = { 0, HeapFrom, HeapBrow, 2.6, 3.6, 4.6, HeapOut };

        /// <summary>How many strips of faces the heap has from the wall to its edge.</summary>
        public static int HeapStrips => HeapRows.Length - 1;

        /// <summary>The moraine has a stone every so many metres across the slope, no bigger than MostStone and within StonesReach of its crest (m).</summary>
        public const double StoneEvery = 0.3, StoneEveryLight = 0.9, LeastStone = 0.16, MostStone = 0.48, StonesReach = 7;

        /// <summary>Triangles of a stone on the scree and on the moraine: what is under the snow is not drawn.</summary>
        public const int ScreeStoneTriangles = 5, MoraineStoneTriangles = 5;

        private static readonly ArtColor White = new ArtColor(0.95f, 0.97f, 1.00f), Shade = new ArtColor(0.42f, 0.60f, 0.82f);
        private static readonly ArtColor Grey = new ArtColor(0.42f, 0.42f, 0.45f), Brown = new ArtColor(0.36f, 0.33f, 0.29f);
        internal static readonly ArtColor Gravel = new ArtColor(0.47f, 0.47f, 0.49f);

        // The cornice across the wall: how far out over the gully each corner is and how high over the lip (m), at a reach of UsualReach. From behind the lip over the
        // crown to the nose, round its tip and back in under it to the rock. The first lies on the snow behind instead
        private static readonly double[] AcrossOut = { -1.6, 0.0, 2.2, 2.0, 1.1, -0.1 }, AcrossUp = { 0, 0.75, 0.25, -0.50, -0.35, -0.95 };
        private const double UsualReach = 2.2;

        /// <summary>The part of a model that has this name, a new one that borrows its lists if there is none.</summary>
        private static ArtPart Part(ArtModel model, string name)
        {
            for (int i = 0; i < model.Parts.Count; i++) if (model.Parts[i].Name == name) return model.Parts[i];

            ArtColor color = name == SnowPart ? White : name == ShadePart ? Shade : name == BrownPart ? Brown : name == GravelPart ? Gravel : Grey;
            ArtPart part = new ArtPart { Name = name, Color = color, Smoothness = name == SnowPart || name == ShadePart ? 0.3f : 0.1f, Texture = name == GravelPart ? ArtTexture.Rock : ArtTexture.None }.Borrow();
            model.Parts.Add(part);
            return part;
        }

        /// <summary>Where the cornice of a gully's left wall begins and ends (course z): the longest piece of its stretch over which no tunnel comes through the wall. False where that is too short.</summary>
        public static bool TryCornice(int seed, int cycle, int gully, out double from, out double to)
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, cycle), since = CorniceFrom;
            from = to = start + CorniceFrom;
            for (double v = CorniceFrom; v <= CorniceTo + CorniceStep; v += CorniceStep)
            {
                bool free = v <= CorniceTo;
                double foot = free ? ScreeLayout.FootX(seed, cycle, gully, -1, v) : 0;
                for (int k = 0; free && k < 4; k++) free = !SnowTunnelThrough.InSlot(seed, foot - 4 * k, start + v);
                if (free) continue;
                if (v - CorniceStep - since > to - from)
                {
                    from = start + since;
                    to = start + v - CorniceStep;
                }
                since = v + CorniceStep;
            }
            return to - from >= CorniceLeast;
        }

        /// <summary>
        /// Adds the cornice along a wall's lip (CouloirFaces.Line of the first face, in the chunk's space), of its course z in [minZ, maxZ). from and to: where it
        /// begins and ends.
        /// </summary>
        public static void AddCornice(ArtModel model, in RockFaceSpec wall, double minZ, double maxZ, double from, double to, bool light)
        {
            if (model == null || wall == null || wall.Line.Count < 2) return;

            // Its stations keep to one count down the course, so that the pieces of two chunks meet
            double step = light ? CorniceStepLight : CorniceStep;
            double first = Math.Max(from, Math.Ceiling(minZ / step - 1e-6) * step), last = Math.Min(to, Math.Ceiling(maxZ / step - 1e-6) * step);
            if (last - first < 0.01) return;

            ArtPart snow = Part(model, SnowPart), shade = Part(model, ShadePart);
            int corners = AcrossOut.Length;
            var here = new Vec3[corners];
            var next = new Vec3[corners];
            Section(wall, first, from, to, here);
            for (double z = first; z < last - 0.01;)
            {
                z = Math.Min(last, (Math.Floor(z / step + 1e-6) + 1) * step);
                Section(wall, z, from, to, next);
                for (int k = 0; k + 1 < corners; k++)
                {
                    // Seen from outside: up over the crown and out from the nose, and from below under it. One long face there on light settings
                    if (light && k == 3) continue;
                    int far = light && k == 4 ? 3 : k;
                    double dOut = AcrossOut[k + 1] - AcrossOut[far], dUp = AcrossUp[k + 1] - AcrossUp[far];
                    var outward = new Vec3((float)((wall.Flip ? 1 : -1) * -dUp), (float)dOut, 0f);
                    if (k == 0) outward = Vec3.Up;
                    ArtPart part = k < 3 ? snow : shade;
                    Face(part, here[far], next[far], here[k + 1], outward);
                    Face(part, next[far], next[k + 1], here[k + 1], outward);
                }
                Vec3[] swap = here;
                here = next;
                next = swap;
            }
        }

        // The cornice's corners at one place down the wall
        private static void Section(RockFaceSpec wall, double z, double from, double to, Vec3[] corners)
        {
            double t = TerrainFeatures.Smooth(0, 1, Math.Min(z - from, to - z) / CorniceEnds);
            RockFaceSpec.Point p = PointAt(wall, z), above = PointAt(wall, z - 4), below = PointAt(wall, z + 4);
            double reach = LeastReach + (MostReach - LeastReach) * TerrainFeatures.ValueNoise(wall.Seed, z / 17, (wall.OriginX + p.X) / 60, SaltMountainTermEdge);

            // Out from the wall, square to the line it stands on
            double alongX = below.X - above.X, alongZ = below.Z - above.Z, length = Math.Max(1e-6, Math.Sqrt(alongX * alongX + alongZ * alongZ)), turn = wall.Flip ? 1 : -1;
            double outX = turn * alongZ / length, outZ = -turn * alongX / length;

            // The snow behind the lip climbs away from it
            double back = Math.Sqrt((p.BackX - p.X) * (double)(p.BackX - p.X) + (p.BackZ - p.Z) * (double)(p.BackZ - p.Z));
            double behind = Math.Min(-AcrossOut[0], back);
            for (int k = 0; k < corners.Length; k++)
            {
                double o = k == 0 ? -behind : AcrossOut[k] < 0 ? AcrossOut[k] : AcrossOut[k] * reach / UsualReach * t;
                double y = k == 0 ? (back > 0.01 ? (p.BackY - p.LipY) * behind / back : 0) - 0.05 : -0.05 * (1 - t) + AcrossUp[k] * t;
                corners[k] = new Vec3((float)(p.X + outX * o), (float)(p.LipY + y), (float)(p.Z + outZ * o));
            }
        }

        // The wall's line at a course z between two of its points
        private static RockFaceSpec.Point PointAt(RockFaceSpec wall, double z)
        {
            float local = (float)(z - wall.OriginZ);
            int i = 0;
            while (i + 2 < wall.Line.Count && wall.Line[i + 1].Z <= local) i++;
            RockFaceSpec.Point a = wall.Line[i], b = wall.Line[i + 1];
            float t = b.Z - a.Z < 1e-4f ? 0f : Math.Max(0f, Math.Min(1f, (local - a.Z) / (b.Z - a.Z)));
            return new RockFaceSpec.Point
            {
                X = a.X + (b.X - a.X) * t, Z = a.Z + (b.Z - a.Z) * t, LipY = a.LipY + (b.LipY - a.LipY) * t, FootY = a.FootY + (b.FootY - a.FootY) * t,
                BackX = a.BackX + (b.BackX - a.BackX) * t, BackY = a.BackY + (b.BackY - a.BackY) * t, BackZ = a.BackZ + (b.BackZ - a.BackZ) * t
            };
        }

        /// <summary>Adds the heap of a fan of scree and the stones on it. snow: the drawn snow's height at a course place.</summary>
        public static void AddScree(ArtModel model, int seed, in ScreeLayout.Fan fan, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            if (model == null || snow == null) return;
            ArtPart part = Part(model, StonePart);
            AddHeap(model, seed, in fan, originX, originZ, snow, light);
            double start = CourseMap.SectionStart(CourseSection.Couloir, fan.Cycle);
            int key = unchecked((fan.Cycle * 4096 + fan.Gully) * 8 + (int)((fan.Z - start) / 300)), count = light ? ScreeStonesLight : ScreeStones;
            for (int n = 0; n < count; n++)
            {
                double U(int k) => TerrainFeatures.U01(seed, key, n * 8 + k, SaltMountainTermStone);

                // Evenly from the wall down to the edge, and inside the half oval
                double o = (n + 0.2 + 0.6 * U(0)) / count, wide = Math.Sqrt(1 - o * o), a = (2 * U(1) - 1) * wide;
                double z = fan.Z + a * 0.96 * ScreeLayout.HalfLong, off = 0.4 + o * (ScreeLayout.Out - 0.7);
                double x = ScreeLayout.FootX(seed, fan.Cycle, fan.Gully, fan.Side, z - start) - fan.Side * off;
                double size = Math.Min(BiggestScree, SmallestScree + (BiggestScree - SmallestScree) * Math.Pow(o, 1.6) * (0.7 + 0.6 * U(2)));
                Stone(U(6) < 0.45 ? Part(model, GravelPart) : part, x - originX, snow(x, z) + Heap(off, a) - (off < HeapOut ? 0.06 : 0), z - originZ, size, 0.7, 5, U(3), U(4), U(5));
            }
        }

        /// <summary>How high the heap lies over the snow, off metres out from the wall's foot and at a share along of the fan's half length from its middle.</summary>
        public static double Heap(double off, double along) => HeapHigh * Math.Max(0, 1 - along * along) * (off <= HeapFrom ? 1 : off <= HeapBrow ? 1 - (1 - BrowShare) * (off - HeapFrom) / (HeapBrow - HeapFrom) : BrowShare * Math.Max(0, (HeapOut - off) / (HeapOut - HeapBrow)));

        /// <summary>
        /// The heap's skin alone: from in behind the foot of the rock over its brow down to the snow, tucked under it at its edge. Rough, and in two greys by turns, as a
        /// slope of stones is from afar.
        /// </summary>
        public static void AddHeap(ArtModel model, int seed, in ScreeLayout.Fan fan, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            ArtPart dark = Part(model, StonePart), pale = Part(model, GravelPart);
            double start = CourseMap.SectionStart(CourseSection.Couloir, fan.Cycle), step = light ? HeapStepLight : HeapStep;
            int edge = HeapStrips;
            var last = new Vec3[edge + 1];
            var here = new Vec3[edge + 1];
            int rows = (int)Math.Round(2 * ScreeLayout.HalfLong / step), key = unchecked(((fan.Cycle * 4096 + fan.Gully) * 8 + (int)((fan.Z - start) / 300)) * 64);
            for (int n = 0; n <= rows; n++)
            {
                double z = fan.Z - ScreeLayout.HalfLong + n * step, along = (z - fan.Z) / ScreeLayout.HalfLong, foot = ScreeLayout.FootX(seed, fan.Cycle, fan.Gully, fan.Side, z - start);
                for (int k = 0; k <= edge; k++)
                {
                    double U(int of) => TerrainFeatures.U01(seed, key + n, 512 + k * 4 + of, SaltMountainTermStone);
                    double off = HeapRows[k] + (k == 0 ? 0 : 0.5 * (U(0) - 0.5)), x = foot - fan.Side * off, ragged = Math.Max(0, 1 - along * along);
                    double up = k == edge ? -0.1 : Heap(HeapRows[k], along) * (1 + 0.16 * (U(1) - 0.5)) - 0.1 + (k < 2 ? 0 : 0.12 * (U(2) - 0.35) * ragged);
                    here[k] = new Vec3((float)(x - originX), (float)(snow(x, z) + up), (float)(z - originZ));
                }
                for (int k = 0; n > 0 && k < edge; k++)
                {
                    Face(TerrainFeatures.U01(seed, key + n, 640 + k, SaltMountainTermStone) < 0.3 ? dark : pale, last[k], here[k], last[k + 1], Vec3.Up);
                    Face(TerrainFeatures.U01(seed, key + n, 648 + k, SaltMountainTermStone) < 0.3 ? dark : pale, here[k], here[k + 1], last[k + 1], Vec3.Up);
                }
                Vec3[] swap = last;
                last = here;
                here = swap;
            }
        }

        /// <summary>Adds the moraine's stones that lie in a rectangle of the course.</summary>
        public static void AddMoraineStones(ArtModel model, int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, double originX, double originZ, Func<double, double, double> snow, bool light)
        {
            if (model == null || snow == null || !MoraineLayout.Enabled(s)) return;
            double every = light ? StoneEveryLight : StoneEvery;
            for (int band = Math.Max(0, GlacierLayout.BandOf(minZ)); band <= GlacierLayout.BandOf(maxZ); band++)
            {
                double end = GlacierLayout.FieldEnd(seed, band);
                if (end + MoraineLayout.From > maxZ || end + MoraineLayout.To < minZ) continue;
                for (int n = (int)Math.Floor(minX / every) - 1; n <= (int)Math.Ceiling(maxX / every); n++)
                {
                    double U(int k) => TerrainFeatures.U01(seed, n, 4096 + band * 16 + k, SaltMountainTermStone);
                    double x = (n + U(0)) * every, spread = 2 * U(1) - 1;

                    // Most of them along the crest
                    double z = MoraineLayout.Crest(seed, band, x) + StonesReach * spread * Math.Sqrt(Math.Abs(spread));
                    if (x < minX || x >= maxX || z < minZ || z >= maxZ) continue;
                    double size = LeastStone + (MostStone - LeastStone) * Math.Pow(U(2), 1.4);
                    Stone(Part(model, U(6) < 0.45 ? BrownPart : StonePart), x - originX, snow(x, z), z - originZ, size, 0.7, 5, U(3), U(4), U(5));
                }
            }
        }

        // A stone half sunk in the snow: a ring of corners at the snow or a little under it, and one over it. size is how wide it is across (m), tall its height as a share of that
        private static void Stone(ArtPart part, double x, double y, double z, double size, double tall, int sides, double turn, double lean, double wide)
        {
            float r = (float)(0.5 * size), high = (float)(size * tall), narrow = (float)(0.68 + 0.32 * wide);
            var middle = new Vec3((float)x, (float)y - 0.14f * high, (float)z);
            var top = middle + new Vec3((float)(lean - 0.5) * r, 0.86f * high, (float)(wide - 0.5) * r);
            Vec3 Corner(int k)
            {
                double angle = 2 * Math.PI * (k % sides + turn) / sides;
                float swell = 0.86f + 0.14f * (((k % sides) * 3 + (int)(lean * 7)) % 3 - 1), across = (float)Math.Cos(angle) * r * swell, along = (float)Math.Sin(angle) * r * swell * narrow;
                return middle + new Vec3(across, (k % sides & 1) == 0 ? 0.08f * high : -0.08f * high, along);
            }
            for (int k = 0; k < sides; k++)
            {
                Vec3 a = Corner(k), b = Corner(k + 1);
                Face(part, a, b, top, (a + b) * 0.5f - middle + Vec3.Up * 0.01f);
            }
        }

        // One triangle, turned to face outward
        private static void Face(ArtPart part, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            Vec3 normal = Vec3.Cross(b - a, c - a);
            if (normal.Length < 1e-5f) return;
            bool turned = Vec3.Dot(normal, outward) < 0f;
            normal = normal.Normalized() * (turned ? -1f : 1f);
            part.Vertices.Add(a);
            part.Vertices.Add(turned ? c : b);
            part.Vertices.Add(turned ? b : c);
            for (int k = 0; k < 3; k++) part.Normals.Add(normal);
        }
    }
}
