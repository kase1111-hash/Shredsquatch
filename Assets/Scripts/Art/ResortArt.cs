using System;
using Shredsquatch.Rendering;
using System.Collections.Generic;
using Shredsquatch.Terrain;
using static Shredsquatch.Art.ResortKit;

namespace Shredsquatch.Art
{
    /// <summary>
    /// The look of the mountain resort. The ground is one even slope all through it (ResortLayout), so a
    /// block of it is the same shape wherever it stands: BuildBlock makes a boulevard's length past one block,
    /// with the crossing above it and the houses either side, once for each Style, and chunks share it. BuildProps is
    /// what is a chunk's own: the shops' names, the springs, the changing rooms, the fires, trees, flags and gates.
    /// All of it is one part on ResortSheet's picture: one draw each. No engine.
    /// </summary>
    public static partial class ResortArt
    {
        /// <summary>The most triangles all of the resort in one chunk takes, and in the Light look.</summary>
        public const int ChunkTriangles = 26000, LightChunkTriangles = 16000;

        /// <summary>It is drawn while the camera is within this of it (m), and in the Light look.</summary>
        public const float ShowDistance = 300f, LightShowDistance = 210f;

        /// <summary>
        /// How brightly the windows, the lamps and the water shine so far down the mountain (km): as Hollypine's, but on early in the
        /// dusk, which is when a rider comes through.
        /// </summary>
        public static float GlowAt(float km)
        {
            float dusk = (float)TerrainFeatures.Smooth(6.0, 7.2, DayCycle.DayKmAt(km));
            return Math.Max(TownArt.GlowAt(km), 0.25f + 0.6f * dusk);
        }

        /// <summary>How far the slope falls a metre, all through the built-up stretch.</summary>
        public static readonly float Slope = (float)CourseMap.Grade(ResortLayout.Start(0) + CourseMap.ResortLength * 0.5);

        /// <summary>What lies on the snow is this far over it (m).</summary>
        private const float Drape = 0.08f;

        /// <summary>The paving of the pavements is this far over it (m): what stands on them stands on that.</summary>
        public const float Pavement = Drape + 0.03f;

        private static float Ground(float z) => -Slope * z;

        #region Blocks

        /// <summary>Everything that makes one block's houses differ from another's.</summary>
        public readonly struct Style : IEquatable<Style>
        {
            /// <summary>The look of the apartments on the boulevard's -x side and on its +x side, and whether they stand uphill of the low houses there.</summary>
            public readonly int Look0, Look1;
            public readonly bool High0, High1, Light;

            public Style(int look0, bool high0, int look1, bool high1, bool light)
            {
                Look0 = look0;
                Look1 = look1;
                High0 = high0;
                High1 = high1;
                Light = light;
            }

            public bool Equals(Style o) => Look0 == o.Look0 && Look1 == o.Look1 && High0 == o.High0 && High1 == o.High1 && Light == o.Light;
            public override bool Equals(object o) => o is Style s && Equals(s);
            public override int GetHashCode() => Look0 + Look1 * 4 + (High0 ? 16 : 0) + (High1 ? 32 : 0) + (Light ? 64 : 0);
        }

        /// <summary>
        /// One block (ResortItemKind.Street) on its way, a step a frame: its origin on the snow in the middle of the boulevard at the
        /// top of the crossing, +Z down the hill, +X across.
        /// </summary>
        public sealed class BlockBuild
        {
            private const int Steps = 5;
            private int _step;

            public readonly Style Style;
            public readonly ArtModel Model;

            public BlockBuild(in Style style)
            {
                Style = style;
                Model = new ArtModel { Name = "Resort/Block" + style.GetHashCode() };
            }

            public bool Done => _step >= Steps;

            /// <summary>The next piece: the street, then either side's apartments, then its low houses.</summary>
            public void Step()
            {
                if (Done) return;
                int step = _step++;
                var k = new ResortKit(Model.Name);
                if (step == 0)
                {
                    Road(k, Style.Light);
                }
                else
                {
                    int side = (step - 1) / 2;
                    bool tall = step % 2 == 1;
                    int look = side == 0 ? Style.Look0 : Style.Look1;
                    ResortLayout.RowsOf(side == 0 ? Style.High0 : Style.High1, out double house, out double low);
                    double length = tall ? ResortLayout.HouseLength : ResortLayout.ChaletLength, off = tall ? ResortLayout.CourtD : (ResortLayout.HouseD + ResortLayout.ChaletOuterD) * 0.5;
                    float z = (float)(ResortLayout.CrossWidth + (tall ? house : low) + length * 0.5);
                    // The street is on the -x side of each house; the other side of the street is its mirror image
                    k.B.Push().Scale(side == 0 ? -1f : 1f, 1f, 1f).Translate((float)off, Ground(z), z);
                    if (tall) Apartments(k, look, Style.Light);
                    else Chalets(k, look, Style.Light);
                    k.B.Pop();
                }
                ResortSheet.Append(Model, k.Build());
            }
        }

        /// <summary>A whole block at once (BlockBuild).</summary>
        public static ArtModel BuildBlock(in Style style)
        {
            var build = new BlockBuild(style);
            while (!build.Done) build.Step();
            return build.Model;
        }

        // The boulevard, the road across, the walk painted over it, the kerbs and the pavements, the bulbs overhead
        private static void Road(ResortKit k, bool light)
        {
            const float Lane = (float)ResortLayout.LaneWidth, Outer = (float)ResortLayout.LaneOuter, Kerb = (float)ResortLayout.KerbD, Front = (float)ResortLayout.HouseD;
            const float Long = (float)ResortLayout.BlockPitch, Cross0 = (float)ResortLayout.CrossRoadFrom, Cross1 = (float)ResortLayout.CrossRoadTo;
            const float Half = (float)ResortLayout.StreetPitch * 0.5f, Walk0 = (float)ResortLayout.CrosswalkFrom, Walk1 = (float)ResortLayout.CrosswalkTo, Top = (float)ResortLayout.CrossWidth;

            Lay(k, ResortInk.Asphalt, -Outer, Outer, 0f, 17f, Drape);
            Lay(k, ResortInk.Asphalt, -Outer, Outer, 17f, Long, Drape);
            Lay(k, ResortInk.Asphalt, -Half, -Outer, Cross0, Cross1, Drape);
            Lay(k, ResortInk.Asphalt, Outer, Half, Cross0, Cross1, Drape);
            for (float z = Walk1 + 3f; z < Long - 2f; z += light ? 28f : 14f)
            {
                Lay(k, ResortInk.Line, -Lane - 0.07f, -Lane + 0.07f, z, z + 3f, Drape + 0.03f);
                Lay(k, ResortInk.Line, Lane - 0.07f, Lane + 0.07f, z, z + 3f, Drape + 0.03f);
            }
            Lay(k, ResortInk.LineYellow, -0.22f, -0.08f, Walk1 + 1.2f, Long, Drape + 0.03f);
            Lay(k, ResortInk.LineYellow, 0.08f, 0.22f, Walk1 + 1.2f, Long, Drape + 0.03f);
            for (float x = Outer + 4f; x < Half - 3f; x += light ? 27f : 13.5f)
            {
                Lay(k, ResortInk.Line, x, x + 2.6f, 5.94f, 6.06f, Drape + 0.03f);
                Lay(k, ResortInk.Line, -x - 2.6f, -x, 5.94f, 6.06f, Drape + 0.03f);
            }
            for (int i = 0; i < 7; i++) Lay(k, ResortInk.Line, -6f + i * 1.83f, -4.95f + i * 1.83f, Walk0, Walk1, Drape + 0.03f);
            Lay(k, ResortInk.Line, 0.4f, Outer, 0.5f, 0.95f, Drape + 0.03f);
            Lay(k, ResortInk.Line, -Outer, -0.4f, Walk1 + 0.7f, Walk1 + 1.15f, Drape + 0.03f);

            for (int side = -1; side <= 1; side += 2)
            {
                // The pavement, from the walk across down to the next crossing: slabs with a kerb to them
                float piece = light ? 24.5f : 12.25f;
                for (float z = Top - 2.5f; z < Long - 1f; z += piece)
                {
                    float z1 = Math.Min(Long, z + piece);
                    var flat = new Face(P(side * (Kerb + Front) * 0.5f, Ground(z) + Pavement, z), P(1f, 0f, 0f), P(0f, Ground(z1) - Ground(z), z1 - z));
                    float half = (Front - Kerb) * 0.5f;
                    k.Picture(flat, -half, 0f, half, 1f, ResortTile.Paving);
                }
                float k0 = side * Outer, k1 = side * Kerb;
                Lay(k, ResortInk.StoneLight, Math.Min(k0, k1), Math.Max(k0, k1), Walk1 + 1f, Long, Drape + 0.12f);
                k.Ink(ResortInk.Stone);
                k.Quad(P(k0, Ground(Walk1 + 1f), Walk1 + 1f), P(k0, Ground(Walk1 + 1f) + Drape + 0.12f, Walk1 + 1f), P(k0, Ground(Long) + Drape + 0.12f, Long), P(k0, Ground(Long), Long), P(-side, 0f, 0f));
            }

            for (int way = 0; way < StreetSignalHead.Count; way++)
            {
                StreetSignalHead.Post(way, out int side, out bool below);
                StreetCrossing c = StreetPlans.Resort.Crossing;
                float x = side * (float)c.PostD, z = (float)(below ? c.PostBelow : c.PostAbove);
                k.B.Push().Translate(x, Ground(z), z);
                StreetSignalArt.Add(k.B, way, light, (b, part) => k.Ink(part == "Trim" ? ResortInk.White : part == "Glass" ? ResortInk.DarkGrey : ResortInk.Charcoal));
                k.B.Pop();
            }

            // Strings of bulbs over the street, from front to front
            ResortInk[] bulbs = { ResortInk.Amber, ResortInk.BulbRed, ResortInk.Lamp, ResortInk.BulbGreen, ResortInk.Amber, ResortInk.BulbBlue };
            int strings = light ? 2 : 3;
            for (int s = 0; s < strings; s++)
            {
                float z = Top + 14f + s * 92f / (strings - 1);
                Bulbs(k, P(-Front, Ground(z) + 10.2f, z), P(Front, Ground(z) + 10.2f, z), 1.7f, light ? 6 : 10, bulbs, s);
            }
        }

        // Bulbs on a wire that hangs from a to b, sag lower in the middle
        private static void Bulbs(ResortKit k, Vec3 a, Vec3 b, float sag, int count, ResortInk[] inks, int first)
        {
            Vec3 last = a;
            for (int i = 1; i <= count; i++)
            {
                float t = (float)i / count;
                Vec3 at = Vec3.Lerp(a, b, t);
                at.Y -= sag * 4f * t * (1f - t);
                k.Ink(ResortInk.Charcoal);
                Vec3 up = P(0f, 0.04f, 0f);
                k.Quad(last, last + up, at + up, at, P(0f, 0f, -1f));
                last = at;
                if (i == count) break;
                k.Ink(inks[(i + first) % inks.Length]);
                k.B.Push().Translate(at.X, at.Y - 0.13f, at.Z).Scale(1f, 1.25f, 1f).Tube(P(0f, -0.15f, 0f), P(0f, 0.12f, 0f), 0.16f, 0f, 4, false, false).Pop();
            }
        }

        // A flat strip on the even slope, straight across it
        private static void Lay(ResortKit k, ResortInk ink, float x0, float x1, float z0, float z1, float lift)
        {
            k.Ink(ink);
            float a = Ground(z0) + lift + Bend(z0), b = Ground(z1) + lift + Bend(z1);
            k.Quad(P(x0, a, z0), P(x1, a, z0), P(x1, b, z1), P(x0, b, z1), Vec3.Up);
        }

        // Above the first crossing the slope is still easing off: the snow is up to 9 cm over the even slope there
        private static float Bend(float z) => 0.12f * Math.Max(0f, 1f - z / 17f);

        #endregion
    }
}
