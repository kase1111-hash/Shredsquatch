using System;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    // What dresses up Hollypine's shop fronts, a tier-1 pass after the string lights: white boards and a lip of
    // snow under every gable, and one of six styles on top of that (TownArt draws the shops themselves)
    public static partial class TownArt
    {
        /// <summary>The styles a shop front is dressed in, apart from its paint and its word.</summary>
        public enum ShopStyle
        {
            /// <summary>A balcony under the gable's window, with shutters.</summary>
            Chalet = 0,
            /// <summary>A bay window over the terrace, a round wreath and a turned drop at the gable's tip.</summary>
            Victorian = 1,
            /// <summary>A little roof over the door and boxes under two windows, all with snow on them.</summary>
            Cottage = 2,
            /// <summary>Stone at the corners and along the foot, crossed timbers in the gable.</summary>
            Lodge = 3,
            /// <summary>A wreath at every window, a garland along the front and more icicles.</summary>
            Holiday = 4,
            /// <summary>Shutters at every window, snow on the sills and a gable over the door.</summary>
            Shutters = 5
        }

        /// <summary>The most triangles a shop's trim takes, and in the Light look.</summary>
        public const int TrimTriangles = 80, LightTrimTriangles = 16;

        /// <summary>
        /// Everything of the trim stays this near the front (m) over the terrace, and higher than TrimClear over
        /// the floor where it reaches out more than TrimProud: people walk there. It is only drawn, never solid,
        /// and nothing of it stands up out of the roof's slopes, which are ridden.
        /// </summary>
        public const float TrimReach = 1.5f, TrimProud = 0.3f, TrimClear = 2.3f;

        /// <summary>A shop's style: another part of its look than its paint (Variant's last six) and its word.</summary>
        public static ShopStyle StyleOf(in TownItem shop) => (ShopStyle)(shop.Variant / Facades.Length % 6);

        /// <summary>A shop's trim alone, on level ground round (0, 0) (for tests).</summary>
        public static ArtModel TrimOnly(in TownItem shop, bool light)
        {
            var job = new Job(new[] { shop }, 0, 0, DefaultChunkSize * 0.5, (x, z) => 0f, light);
            job.Tier1(shop, ShopTrim);
            return job.Solids.Build();
        }

        private sealed partial class Job
        {
            // Two flat things one over the other are this far apart at the least (m), as the windows from their
            // wall (WindowGap): the first town is 9 km from the origin
            private const float TrimGap = 0.1f;

            private void Trimmed(in TownItem shop)
            {
                float len = (float)shop.Length, wall = (float)shop.Width * 0.5f - 0.05f;
                RoofShape roof = ShopRoof(shop);
                ShopStyle style = StyleOf(shop);
                ModelBuilder b = Solids;
                FaceStreet(b, shop, ShopFloor(shop, _ground, out _));

                // The gable's boards and the lip of snow over them
                float rake = roof.HalfAcross + 0.03f;
                P(b, "Trim");
                Rake(b, roof, 0.16f, 0.46f, rake);
                P(b, "Snow");
                Rake(b, roof, -0.02f, 0.16f, rake);

                float low = 0.3f + ShopStorey + 0.8f, high = 0.3f + ShopStorey + 2.2f;      // the upper windows
                if (_light)
                {
                    // Two wide shutters, at the ends of the row of windows
                    P(b, ShutterPart(shop));
                    for (int s = -1; s <= 1; s += 2) Panel(b, s * (len * 0.5f - 0.6f), 0.35f, low + 0.05f, high + 0.05f, wall + TrimGap);
                    b.Pop();
                    return;
                }

                // Snow on the chimney
                P(b, "Snow");
                float chimney = roof.Eave + (roof.Ridge - roof.Eave) * 0.6f + 1.9f, cx = len * 0.2f, cz = -(float)shop.Width * 0.2f;
                Quad(b, new Vec3(cx - 0.48f, chimney, cz - 0.48f), new Vec3(cx + 0.48f, chimney, cz - 0.48f),
                    new Vec3(cx + 0.48f, chimney, cz + 0.48f), new Vec3(cx - 0.48f, chimney, cz + 0.48f), Vec3.Up);
                Icicles(b, roof, style == ShopStyle.Holiday ? 4 : 3, rake);

                // The upper windows, as Shop puts them
                int windows = Math.Max(2, (int)(len / 3.2f));
                float pitch = (len - 2f) / windows, first = -len * 0.5f + 1f + pitch * 0.5f;
                switch (style)
                {
                    case ShopStyle.Chalet: Chalet(b, shop, roof, wall); break;
                    case ShopStyle.Victorian: Victorian(b, roof, wall, first + (windows - 1) * pitch); break;
                    case ShopStyle.Cottage: Cottage(b, wall, first, first + (windows - 1) * pitch); break;
                    case ShopStyle.Lodge: Lodge(b, roof, wall, len); break;
                    case ShopStyle.Holiday: Holiday(b, wall, len, first, pitch, Math.Min(5, windows)); break;
                    default: Shutters(b, shop, wall, first, pitch, windows); break;
                }
                b.Pop();
            }

            // Shutters in a colour the wall is not (the Light look has only every other paint: PaintOf)
            private string ShutterPart(in TownItem shop)
            {
                int paint = shop.Variant % Facades.Length;
                switch (_light ? paint / 2 * 2 : paint)
                {
                    case 0:
                    case 2: return "Evergreen";
                    case 3:
                    case 4: return "Trim";
                    default: return "Accent";
                }
            }

            // A strip along both slopes of the gable's front edge, from a to b under the roof
            private static void Rake(ModelBuilder m, in RoofShape roof, float a, float b, float z)
            {
                var way = new Vec3(0f, 0f, 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * roof.HalfAlong;
                    Quad(m, new Vec3(x, roof.Eave - b, z), new Vec3(0f, roof.Ridge - b, z), new Vec3(0f, roof.Ridge - a, z), new Vec3(x, roof.Eave - a, z), way);
                }
            }

            // Icicles of uneven lengths under the lower half of both slopes, in the paint that is on
            private static void Icicles(ModelBuilder b, in RoofShape roof, int aSide, float rake)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < aSide; i++)
                    {
                        float share = 0.1f + 0.62f * (i + (s > 0 ? 0.35f : 0f)) / aSide;
                        float x = s * roof.HalfAlong * (1f - share), y = roof.Eave + (roof.Ridge - roof.Eave) * share - 0.42f;
                        float length = 0.38f + 0.27f * ((i * 2 + (s > 0 ? 1 : 0)) % 3);
                        b.Tube(new Vec3(x, y, rake - 0.12f), new Vec3(x, y - length, rake - 0.12f), 0.08f, 0f, 3, false, false);
                    }
                }
            }

            // An upright rectangle half wide, facing the street
            private static void Panel(ModelBuilder b, float x, float half, float y0, float y1, float z) => WindowQuad(b, x - half, x + half, y0, y1, z);

            private void Chalet(ModelBuilder b, in TownItem shop, in RoofShape roof, float wall)
            {
                // Its floor over the garland, its rail under the window
                float y = roof.Eave + 0.27f, front = wall + 1.0f;
                P(b, "Timber");
                b.Push().Translate(0f, y, wall + 0.5f).Box(3.3f, 0.12f, 1.0f).Pop();
                b.Push().Translate(0f, y + 0.82f, front).Box(3.3f, 0.12f, 0.1f).Pop();
                for (int i = 0; i < 5; i++) Panel(b, -1.4f + i * 0.7f, 0.16f, y + 0.06f, y + 0.76f, front - 0.02f);

                P(b, ShutterPart(shop));
                for (int s = -1; s <= 1; s += 2) Panel(b, s * 0.72f, 0.22f, roof.Ridge - 2.4f, roof.Ridge - 1.4f, wall + TrimGap);
            }

            private void Victorian(ModelBuilder b, in RoofShape roof, float wall, float at)
            {
                // The bay: three sides over a sloping foot, a window in each, snow on top
                const float Out = 0.75f, Wide = 1.25f, Narrow = 0.75f, Foot = 3.0f, Low = 3.7f, High = 5.75f;
                var a0 = new Vec3(at - Wide, 0f, wall); var a1 = new Vec3(at - Narrow, 0f, wall + Out);
                var a2 = new Vec3(at + Narrow, 0f, wall + Out); var a3 = new Vec3(at + Wide, 0f, wall);
                Vec3[] round = { a0, a1, a2, a3 };
                Vec3[] ways = { new Vec3(-Out, 0f, Wide - Narrow), new Vec3(0f, 0f, 1f), new Vec3(Out, 0f, Wide - Narrow) };
                Vec3 Up(Vec3 p, float y) => new Vec3(p.X, y, p.Z);
                var under = new Vec3(at, Foot, wall);
                P(b, "Trim");
                for (int i = 0; i < 3; i++)
                {
                    Quad(b, Up(round[i], Low), Up(round[i + 1], Low), Up(round[i + 1], High), Up(round[i], High), ways[i]);
                    b.Triangle(Up(round[i], Low), Up(round[i + 1], Low), under, ways[i] + new Vec3(0f, -0.7f, 0f));
                }
                P(b, "Windows");
                for (int i = 0; i < 3; i++)
                {
                    Vec3 way = ways[i].Normalized() * TrimGap;
                    Vec3 p = Vec3.Lerp(round[i], round[i + 1], 0.16f) + way, q = Vec3.Lerp(round[i], round[i + 1], 0.84f) + way;
                    Quad(b, Up(p, Low + 0.45f), Up(q, Low + 0.45f), Up(q, High - 0.3f), Up(p, High - 0.3f), way);
                }
                P(b, "Snow");
                var over = new Vec3(at, High + 0.3f, wall);
                for (int i = 0; i < 3; i++) b.Triangle(Up(round[i], High), Up(round[i + 1], High), over, new Vec3(ways[i].X, 1f, ways[i].Z));

                // The wreath in the gable, under its window
                P(b, "Evergreen");
                float y = roof.Ridge - 2.93f, z = wall + TrimGap;
                for (int i = 0; i < 8; i++)
                {
                    double t0 = i * Math.PI / 4, t1 = (i + 1) * Math.PI / 4;
                    float c0 = (float)Math.Cos(t0), s0 = (float)Math.Sin(t0), c1 = (float)Math.Cos(t1), s1 = (float)Math.Sin(t1);
                    Quad(b, new Vec3(c0 * 0.21f, y + s0 * 0.21f, z), new Vec3(c0 * 0.42f, y + s0 * 0.42f, z),
                        new Vec3(c1 * 0.42f, y + s1 * 0.42f, z), new Vec3(c1 * 0.21f, y + s1 * 0.21f, z), new Vec3(0f, 0f, 1f));
                }

                // The turned drop at the gable's tip
                P(b, "Trim");
                var tip = new Vec3(0f, roof.Ridge - 0.45f, roof.HalfAcross - 0.1f);
                b.Tube(tip, tip - new Vec3(0f, 0.3f, 0f), 0.05f, 0.16f, 3, false, false);
                b.Tube(tip - new Vec3(0f, 0.3f, 0f), tip - new Vec3(0f, 0.75f, 0f), 0.16f, 0f, 3, false, false);
            }

            private void Cottage(ModelBuilder b, float wall, float left, float right)
            {
                // The roof over the door on two struts: snow on it, a pale board along its edge
                const float X0 = -0.95f, X1 = 1.55f, Back = 3.95f, Front = 3.5f;
                float edge = wall + 1.2f;
                var l0 = new Vec3(X0, Back, wall); var l1 = new Vec3(X0, Front, edge);
                var r0 = new Vec3(X1, Back, wall); var r1 = new Vec3(X1, Front, edge);
                P(b, "Snow");
                Quad(b, l0, l1, r1, r0, Vec3.Up);
                P(b, "Trim");
                Panel(b, (X0 + X1) * 0.5f, (X1 - X0) * 0.5f, Front - 0.2f, Front, edge);
                P(b, "Timber");
                Quad(b, l0, l1, r1, r0, new Vec3(0f, -1f, 0f));
                for (int s = 0; s < 2; s++)
                {
                    float x = s == 0 ? X0 + 0.15f : X1 - 0.15f;
                    b.Tube(new Vec3(x, 2.5f, wall), new Vec3(x, Front - 0.05f, edge - 0.15f), 0.07f, 0.07f, 3, false, false);
                }

                // A box under the first window and the last, with snow in it
                float top = 0.3f + ShopStorey + 0.72f;
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? left : right;
                    P(b, "Timber");
                    b.Push().Translate(x, top - 0.17f, wall + 0.2f).Box(1.4f, 0.34f, 0.4f).Pop();
                    P(b, "Snow");
                    Quad(b, new Vec3(x - 0.7f, top + TrimGap, wall), new Vec3(x + 0.7f, top + TrimGap, wall),
                        new Vec3(x + 0.7f, top + 0.02f, wall + 0.46f), new Vec3(x - 0.7f, top + 0.02f, wall + 0.46f), Vec3.Up);
                }
            }

            private void Lodge(ModelBuilder b, in RoofShape roof, float wall, float len)
            {
                // Stone at both corners, up to the eaves, and along the foot of the wall
                float half = len * 0.5f, z = wall + 0.15f;
                P(b, "Stone");
                for (int s = -1; s <= 1; s += 2)
                {
                    float inner = s * (half - 0.7f), outer = s * (half + 0.05f);
                    WindowQuad(b, Math.Min(inner, outer), Math.Max(inner, outer), 0.3f, roof.Eave - 0.05f, z);
                    Quad(b, new Vec3(inner, 0.3f, wall), new Vec3(inner, 0.3f, z), new Vec3(inner, roof.Eave - 0.05f, z), new Vec3(inner, roof.Eave - 0.05f, wall), new Vec3(-s, 0f, 0f));
                }
                float right = half - 0.7f;
                WindowQuad(b, 1.45f, right, 0.3f, 0.85f, z);
                WindowQuad(b, -right, -0.75f, 0.3f, 0.85f, z);
                P(b, "Snow");
                Quad(b, new Vec3(1.45f, 0.86f, wall), new Vec3(1.45f, 0.86f, z), new Vec3(right, 0.86f, z), new Vec3(right, 0.86f, wall), Vec3.Up);
                Quad(b, new Vec3(-right, 0.86f, wall), new Vec3(-right, 0.86f, z), new Vec3(-0.75f, 0.86f, z), new Vec3(-0.75f, 0.86f, wall), Vec3.Up);

                // The timbers in the gable: a tie under the window, a post below it and a brace to each side
                P(b, "Timber");
                float tie = roof.Ridge - 2.62f, foot = roof.Eave + 0.1f, slope = (roof.Ridge - roof.Eave) / roof.HalfAlong;
                float reach = (roof.Ridge - 0.5f - tie) / slope;
                Beam(b, new Vec3(-reach, tie, z), new Vec3(reach, tie, z), 0.13f);
                float wide = (roof.Ridge - 0.5f - foot) / slope - 0.4f;
                Beam(b, new Vec3(-wide, foot, z), new Vec3(wide, foot, z), 0.13f);
                for (int s = -1; s <= 1; s += 2) Beam(b, new Vec3(s * reach * 0.35f, foot + 0.13f, z), new Vec3(s * reach * 0.95f, tie - 0.13f, z), 0.11f);
                Beam(b, new Vec3(0f, foot + 0.13f, z), new Vec3(0f, tie - 0.13f, z), 0.13f);
            }

            // A flat timber half wide from one point to another, facing the street
            private static void Beam(ModelBuilder b, Vec3 from, Vec3 to, float half)
            {
                Vec3 along = (to - from).Normalized();
                var across = new Vec3(-along.Y * half, along.X * half, 0f);
                Quad(b, from - across, to - across, to + across, from + across, new Vec3(0f, 0f, 1f));
            }

            private void Holiday(ModelBuilder b, float wall, float len, float first, float pitch, int wreaths)
            {
                // On the glass of every window
                float z = wall + WindowGap + TrimGap, y = 0.3f + ShopStorey + 1.55f;
                for (int i = 0; i < wreaths; i++)
                {
                    float x = first + i * pitch;
                    P(b, "Evergreen");
                    const float R = 0.4f;
                    var top = new Vec3(x, y + R, z); var low = new Vec3(x, y - R, z);
                    var tl = new Vec3(x - R * 0.87f, y + R * 0.5f, z); var bl = new Vec3(x - R * 0.87f, y - R * 0.5f, z);
                    var tr = new Vec3(x + R * 0.87f, y + R * 0.5f, z); var br = new Vec3(x + R * 0.87f, y - R * 0.5f, z);
                    Quad(b, top, tl, bl, low, new Vec3(0f, 0f, 1f));
                    Quad(b, top, low, br, tr, new Vec3(0f, 0f, 1f));
                    P(b, "Accent");
                    Panel(b, x, 0.13f, y - R - 0.12f, y - R + 0.14f, z + TrimGap);
                }

                // A garland in one swag over the shop window on the right
                P(b, "Evergreen");
                float from = 1.7f, to = len * 0.5f - 0.6f, hang = 0.3f + ShopStorey - 0.05f;
                var dip = new Vec3((from + to) * 0.5f, hang - 0.5f, wall + 0.22f);
                b.Tube(new Vec3(from, hang, wall + 0.2f), dip, 0.1f, 0.13f, 3, false, false);
                b.Tube(dip, new Vec3(to, hang, wall + 0.2f), 0.13f, 0.1f, 3, false, false);
            }

            private void Shutters(ModelBuilder b, in TownItem shop, float wall, float first, float pitch, int windows)
            {
                float low = 0.3f + ShopStorey + 0.8f, high = 0.3f + ShopStorey + 2.2f;
                P(b, ShutterPart(shop));
                for (int i = 0; i < windows; i++)
                {
                    for (int s = -1; s <= 1; s += 2) Panel(b, first + i * pitch + s * 0.8f, 0.22f, low - 0.05f, high + 0.05f, wall + TrimGap);
                }
                P(b, "Snow");
                for (int i = 0; i < windows; i++)
                {
                    float x = first + i * pitch;
                    Quad(b, new Vec3(x - 0.6f, low + 0.02f, wall), new Vec3(x + 0.6f, low + 0.02f, wall),
                        new Vec3(x + 0.6f, low - 0.06f, wall + 0.4f), new Vec3(x - 0.6f, low - 0.06f, wall + 0.4f), Vec3.Up);
                }

                // The gable over the door, under snow
                const float X0 = -0.95f, X1 = 1.55f, Eave = 3.35f, Tip = 3.95f;
                float edge = wall + 0.7f, m = (X0 + X1) * 0.5f;
                P(b, "Trim");
                b.Triangle(new Vec3(X0 + 0.1f, Eave, edge - 0.05f), new Vec3(X1 - 0.1f, Eave, edge - 0.05f), new Vec3(m, Tip - 0.05f, edge - 0.05f), new Vec3(0f, 0f, 1f));
                Quad(b, new Vec3(X0, Eave, wall), new Vec3(X0, Eave, edge), new Vec3(X1, Eave, edge), new Vec3(X1, Eave, wall), new Vec3(0f, -1f, 0f));
                P(b, "Snow");
                Quad(b, new Vec3(X0, Eave, wall), new Vec3(X0, Eave, edge), new Vec3(m, Tip, edge), new Vec3(m, Tip, wall), new Vec3(-1f, 1f, 0f));
                Quad(b, new Vec3(X1, Eave, wall), new Vec3(X1, Eave, edge), new Vec3(m, Tip, edge), new Vec3(m, Tip, wall), new Vec3(1f, 1f, 0f));
            }
        }
    }
}
