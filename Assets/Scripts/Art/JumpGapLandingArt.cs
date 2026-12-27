using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// What stands on the far side of a built ramp to land on (JumpGapLanding), in the chunk's own frame over the snow as it lies: its body
    /// (Plan), the solids made from that (Top is ridden, Walls stop, RailLine is ground) and its look (Add), which goes into the ramp's own model and is
    /// made of what the ramp is made of: presents and a toy workshop in the light show, sawn ice on the lake, packed snow and a stone shelter in the
    /// couloir, logs in the trees and over the cliffs. Engine-free.
    /// </summary>
    public static class JumpGapLandingArt
    {
        /// <summary>A top stands at least this far over the snow under it, for which it is raised by no more than this (m).</summary>
        public const float LeastOver = 0.35f, MostLift = 0.6f;

        /// <summary>A wall ends this far under the edge of the top, or a board would catch on it there, and goes this deep into the snow (m).</summary>
        public const float WallUnder = 0.65f, WallDeep = 1f;

        /// <summary>The edge of what is ridden goes down this far (m).</summary>
        public const float Rim = 0.18f;

        /// <summary>Half as thick as a log and a pipe that are ground (m).</summary>
        public const float LogRadius = 0.3f, PipeRadius = 0.1f;

        // The foot of a bank and of a deck's sides lies this far under the snow (m)
        private const float Under = 0.12f;

        // A block's rail stays this far over the snow (m), and one bend of a rail is no further than this from the next
        private const float RailOver = 0.3f;
        private const double RailStep = 5;

        /// <summary>One landing over the real snow: heights are the chunk's own.</summary>
        public readonly struct Body
        {
            internal readonly JumpGapArt.Frame Frame;
            public readonly JumpGapLanding Landing;

            /// <summary>The height of its top at Near and at TopEnd, a straight line between them; of a rail from the end of its foot to Far.</summary>
            public readonly float NearY, EndY;

            /// <summary>The height of a block's rail at Far.</summary>
            public readonly float RailY;

            internal Body(in JumpGapArt.Frame frame, in JumpGapLanding landing, float nearY, float endY, float railY)
            {
                Frame = frame;
                Landing = landing;
                NearY = nearY;
                EndY = endY;
                RailY = railY;
            }

            // Where the straight line begins
            private double Start => Landing.Kind == JumpGapLandingKind.Rail ? Landing.Near + JumpGapLanding.RailFoot : Landing.Near;

            /// <summary>The height of what is ridden so far past the lip: the bank, the top, or the rail.</summary>
            public float TopY(double along)
            {
                JumpGapLanding l = Landing;
                if (l.Kind == JumpGapLandingKind.Rail && along < Start)
                {
                    float foot = Frame.Snow(l.Near, 0) + (float)JumpGapLanding.RailFootTop;
                    double share = (along - l.Near) / JumpGapLanding.RailFoot;
                    return Math.Max(foot + (NearY - foot) * (float)share, Frame.Snow(along, 0) + (float)JumpGapLanding.RailFootTop);
                }
                if (along < l.Near)
                {
                    float foot = Frame.Snow(l.From, 0) - Under;
                    return foot + (NearY - foot) * (float)((along - l.From) / l.Bank);
                }
                if (along <= l.TopEnd) return NearY + (EndY - NearY) * (float)((along - Start) / (l.TopEnd - Start));
                return RailOf(along);
            }

            /// <summary>The height of a block's rail, which begins over the last of its top.</summary>
            public float RailOf(double along)
            {
                double from = Landing.TopEnd - JumpGapLanding.RailLap;
                float first = NearY + (EndY - NearY) * (float)((from - Landing.Near) / (Landing.TopEnd - Landing.Near)) + (float)JumpGapLanding.RailLift;
                return first + (RailY - first) * (float)((along - from) / (Landing.Far - from));
            }
        }

        /// <summary>
        /// Lays a ramp's landing over the snow: the straight line of its top, raised where the snow comes up to it. ground gives the snow's height at a course x
        /// and z, in the chunk's own frame (origin at course (originX, originZ)).
        /// </summary>
        public static Body Plan(in JumpGapLip lip, double originX, double originZ, Func<double, double, float> ground)
        {
            var f = new JumpGapArt.Frame(in lip, originX, originZ, ground);
            JumpGapLanding l = lip.Landing;
            bool rail = l.Kind == JumpGapLandingKind.Rail;
            double start = rail ? l.Near + JumpGapLanding.RailFoot : l.Near, end = l.TopEnd;
            float nearY = f.Snow(start, 0) + (float)l.TopAt(start), endY = f.Snow(end, 0) + (float)l.TopAt(end);

            float lift = 0f;
            int steps = Math.Max(1, (int)Math.Ceiling(end - start));
            for (int i = 0; i <= steps; i++)
            {
                float line = nearY + (endY - nearY) * i / steps;
                double along = start + (end - start) * i / steps;
                for (int side = rail ? 0 : -1; side <= (rail ? 0 : 1); side++) lift = Math.Max(lift, f.Snow(along, side * l.Half) + LeastOver - line);
            }
            lift = Math.Min(lift, MostLift);
            var body = new Body(in f, in l, nearY + lift, endY + lift, f.Snow(l.Far, 0) + (float)l.FarTop);
            if (l.Kind != JumpGapLandingKind.Block) return body;

            // Its rail's far end is raised until the whole of it is over the snow
            double from = l.TopEnd - JumpGapLanding.RailLap;
            float raise = 0f;
            for (double along = Math.Ceiling(l.TopEnd); along <= l.Far; along += 1)
            {
                raise = Math.Max(raise, (f.Snow(along, 0) + RailOver - body.RailOf(along)) / (float)((along - from) / (l.Far - from)));
            }
            return new Body(in f, in l, body.NearY, body.EndY, body.RailY + Math.Min(raise, MostLift));
        }

        #region Its solids

        // Where the rows of a bank lie: shares of the way up it. Its side runs out into the snow up to the second and is a wall from the third on
        private static double[] BankRows(in JumpGapLanding l)
        {
            if (l.Kind == JumpGapLandingKind.Deck) return new[] { 0, 0.5, 1.0 };
            double low = Math.Min(0.6, WallUnder / l.NearTop), high = Math.Min(0.88, 1.05 / l.NearTop);
            return new[] { 0, low, high, 1.0 };
        }

        /// <summary>
        /// What is ridden: the bank and the top, with the snow that runs out at the sides of a deck and of a bank's low part, as one part. Null for a rail.
        /// </summary>
        public static ArtPart Top(in Body body)
        {
            if (!body.Landing.IsSolid) return null;
            var b = new ModelBuilder("JumpGapLandingTop");
            b.Paint("Solid", JumpGapArt.SnowColor);
            Ridden(b, in body, 1);
            Slopes(b, in body, 0, 1);
            Rims(b, in body);
            if (body.Landing.Kind == JumpGapLandingKind.Deck) End(b, in body, 0f, WallDeep);
            return b.Build().Parts[0];
        }

        /// <summary>What stops: the sides of a house and a block and of their bank, and their end. Null for a rail and for a deck, which has slopes of snow.</summary>
        public static ArtPart Walls(in Body body)
        {
            if (!HasWalls(in body.Landing)) return null;
            var b = new ModelBuilder("JumpGapLandingWalls");
            b.Paint("Solid", JumpGapArt.SnowColor);
            Sides(b, in body, body.Landing.From, body.Landing.TopEnd, 0, WallUnder, WallDeep);
            End(b, in body, WallUnder, WallDeep);
            return b.Build().Parts[0];
        }

        private static bool HasWalls(in JumpGapLanding l) => l.Kind == JumpGapLandingKind.House || l.Kind == JumpGapLandingKind.Block;

        /// <summary>
        /// The line that is ground, from its uphill end down: the points of a rail or of a block's rail, and the height of what is under each of them. Both are
        /// cleared first; empty for a house and a deck.
        /// </summary>
        public static void RailLine(in Body body, List<Vec3> points, List<float> snow)
        {
            points.Clear();
            snow.Clear();
            JumpGapLanding l = body.Landing;
            double from;
            if (l.Kind == JumpGapLandingKind.Rail)
            {
                // A point to every metre of the foot, which follows the snow
                for (int i = 0; i < (int)JumpGapLanding.RailFoot; i++) Add(in body, l.Near + i, body.TopY(l.Near + i), body.Frame.Snow(l.Near + i, 0), points, snow);
                from = l.Near + JumpGapLanding.RailFoot;
            }
            else if (l.Kind == JumpGapLandingKind.Block)
            {
                // Over the end of the top it is the block that is under it
                double first = l.TopEnd - JumpGapLanding.RailLap;
                Add(in body, first, body.RailOf(first), body.TopY(first), points, snow);
                Add(in body, l.TopEnd, body.RailOf(l.TopEnd), body.TopY(l.TopEnd), points, snow);
                from = l.TopEnd + 0.3;
            }
            else return;

            int pieces = Math.Max(1, (int)Math.Ceiling((l.Far - from) / RailStep));
            for (int i = 0; i <= pieces; i++)
            {
                double along = from + (l.Far - from) * i / pieces;
                Add(in body, along, l.Kind == JumpGapLandingKind.Block ? body.RailOf(along) : body.TopY(along), body.Frame.Snow(along, 0), points, snow);
            }
        }

        private static void Add(in Body body, double along, float y, float under, List<Vec3> points, List<float> snow)
        {
            points.Add(body.Frame.At(along, 0, y));
            snow.Add(under);
        }

        // Over the whole width, the bank's rows and then the top, in so many pieces down its length
        private static void Ridden(ModelBuilder b, in Body body, int pieces)
        {
            JumpGapLanding l = body.Landing;
            double[] rows = BankRows(in l);
            for (int i = 0; i + 1 < rows.Length; i++) Strip(b, in body, l.From + l.Bank * rows[i], l.From + l.Bank * rows[i + 1], l.Half, 0f);
            for (int i = 0; i < pieces; i++) Strip(b, in body, l.Near + (l.TopEnd - l.Near) * i / pieces, l.Near + (l.TopEnd - l.Near) * (i + 1) / pieces, l.Half, 0f);
        }

        private static void Strip(ModelBuilder b, in Body body, double a0, double a1, double half, float over)
        {
            float y0 = body.TopY(a0) + over, y1 = body.TopY(a1) + over;
            JumpGapArt.Quad(b, body.Frame.At(a0, -half, y0), body.Frame.At(a1, -half, y1), body.Frame.At(a1, half, y1), body.Frame.At(a0, half, y0), Vec3.Up);
        }

        // Where the snow beside the edge of what is ridden has run out: as far to the side as that is high there, up to what the kind has room for
        private static Vec3 Out(in Body body, double along, int side, double most)
        {
            JumpGapLanding l = body.Landing;
            double high = body.TopY(along) - body.Frame.Snow(along, side * l.Half), across = side * (l.Half + Math.Max(0.02, Math.Min(most, high + 0.1)));
            return body.Frame.At(along, across, Math.Min(body.Frame.Snow(along, across) - Under, body.TopY(along) - 0.02f));
        }

        // The snow at both sides of a deck, all along it, and of the low part of a bank. from, to: the share of the way down them that is drawn
        private static void Slopes(ModelBuilder b, in Body body, float from, float to)
        {
            JumpGapLanding l = body.Landing;
            bool deck = l.Kind == JumpGapLandingKind.Deck;
            double[] rows = BankRows(in l);
            double most = deck ? JumpGapLanding.DeckSide : JumpGapLanding.BankSide;
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 outward = Outward(in body, side) + new Vec3(0f, 0.8f, 0f);
                int last = deck ? rows.Length + 1 : 2;
                for (int i = 0; i < last; i++)
                {
                    double a0 = Row(in l, rows, i), a1 = Row(in l, rows, i + 1);
                    // Up to where the wall is as high as a rider's knee it draws in again
                    double out1 = !deck && i == 1 ? 0 : most;
                    Vec3 e0 = Edge(in body, a0, side), e1 = Edge(in body, a1, side), o0 = Out(in body, a0, side, most), o1 = Out(in body, a1, side, out1);
                    JumpGapArt.Quad(b, Vec3.Lerp(e0, o0, from), Vec3.Lerp(e1, o1, from), Vec3.Lerp(e1, o1, to), Vec3.Lerp(e0, o0, to), outward);
                }
            }
        }

        // The bank's rows, and after them the middle and the end of the top
        private static double Row(in JumpGapLanding l, double[] rows, int i)
        {
            return i < rows.Length ? l.From + l.Bank * rows[i] : i == rows.Length ? 0.5 * (l.Near + l.TopEnd) : l.TopEnd;
        }

        private static Vec3 Edge(in Body body, double along, int side, float under = 0f) => body.Frame.At(along, side * body.Landing.Half, body.TopY(along) - under);

        private static Vec3 Outward(in Body body, int side)
        {
            Vec3 across = body.Frame.At(body.Landing.Near, side, 0) - body.Frame.At(body.Landing.Near, 0, 0);
            return across;
        }

        private static Vec3 Ahead(in Body body) => body.Frame.At(body.Landing.Near + 1, 0, 0) - body.Frame.At(body.Landing.Near, 0, 0);

        // The edge of the top, a hand high, where nothing runs out beside it
        private static void Rims(ModelBuilder b, in Body body)
        {
            JumpGapLanding l = body.Landing;
            if (!HasWalls(in l)) return;
            double from = l.From + l.Bank * BankRows(in l)[2];
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 outward = Outward(in body, side);
                JumpGapArt.Quad(b, Edge(in body, from, side), Edge(in body, l.Near, side), Edge(in body, l.Near, side, Rim), Edge(in body, from, side, Rim), outward);
                JumpGapArt.Quad(b, Edge(in body, l.Near, side), Edge(in body, l.TopEnd, side), Edge(in body, l.TopEnd, side, Rim), Edge(in body, l.Near, side, Rim), outward);
            }
            JumpGapArt.Quad(b, Edge(in body, l.TopEnd, -1), Edge(in body, l.TopEnd, 1), Edge(in body, l.TopEnd, 1, Rim), Edge(in body, l.TopEnd, -1, Rim), Ahead(in body));
        }

        // Straight sides from one place along it to another, so far in from the edge, from so far under the top down into the snow
        private static void Sides(ModelBuilder b, in Body body, double from, double to, double inset, float under, float deep)
        {
            JumpGapLanding l = body.Landing;
            double across = l.Half - inset;
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 outward = Outward(in body, side);
                for (int i = 0; i < 2; i++)
                {
                    // The bank's part of it, from where the wall comes out of the snow, and the top's
                    double a0 = i == 0 ? Math.Max(from, l.From + l.Bank * BankRows(in l)[1]) : Math.Max(from, l.Near), a1 = i == 0 ? Math.Min(to, l.Near) : to;
                    if (a1 - a0 < 0.01) continue;
                    int pieces = Math.Max(1, (int)Math.Round((a1 - a0) / 4));
                    for (int k = 0; k < pieces; k++)
                    {
                        double s0 = a0 + (a1 - a0) * k / pieces, s1 = a0 + (a1 - a0) * (k + 1) / pieces;
                        float f0 = body.Frame.Snow(s0, side * across) - deep, f1 = body.Frame.Snow(s1, side * across) - deep;
                        JumpGapArt.Quad(b, body.Frame.At(s0, side * across, Math.Max(f0, body.TopY(s0) - under)), body.Frame.At(s1, side * across, Math.Max(f1, body.TopY(s1) - under)),
                            body.Frame.At(s1, side * across, f1), body.Frame.At(s0, side * across, f0), outward);
                    }
                }
            }
        }

        // The wall at the end of the top
        private static void End(ModelBuilder b, in Body body, float under, float deep, double inset = 0)
        {
            JumpGapLanding l = body.Landing;
            double along = l.TopEnd - inset, across = l.Half - inset;
            float top = body.TopY(l.TopEnd) - under;
            JumpGapArt.Quad(b, body.Frame.At(along, -across, top), body.Frame.At(along, across, top), body.Frame.At(along, across, Math.Min(top, body.Frame.Snow(along, across) - deep)),
                body.Frame.At(along, -across, Math.Min(top, body.Frame.Snow(along, -across) - deep)), Ahead(in body));
            if (l.Kind != JumpGapLandingKind.Deck) return;

            // Beside it, the end of the slopes
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 edge = Edge(in body, l.TopEnd, side), foot = body.Frame.At(l.TopEnd, side * l.Half, body.Frame.Snow(l.TopEnd, side * l.Half) - deep);
                b.Triangle(edge, Out(in body, l.TopEnd, side, JumpGapLanding.DeckSide), foot, Ahead(in body));
            }
        }

        #endregion

        #region Its look

        private static readonly ArtColor StoneColor = new ArtColor(0.46f, 0.47f, 0.50f), DoorGreen = new ArtColor(0.16f, 0.42f, 0.24f), PlankColor = new ArtColor(0.52f, 0.36f, 0.22f);
        private static readonly ArtColor WindowColor = new ArtColor(1f, 0.80f, 0.42f), WindowGlow = new ArtColor(0.55f, 0.38f, 0.14f);

        /// <summary>Adds the landing as it is seen to b, the ramp's own builder. The light one is plainer.</summary>
        public static void Add(ModelBuilder b, in JumpGapLip lip, in Body body, bool light)
        {
            JumpGapLanding l = body.Landing;
            if (!l.Exists) return;
            if (l.Kind == JumpGapLandingKind.Rail)
            {
                Rail(b, in lip, in body, light);
                Heaps(b, in body);
                return;
            }

            JumpGapArt.Snow(b);
            Ridden(b, in body, 1);
            Strip(b, in body);
            NearEdge(b, in lip, in body);
            switch (l.Kind)
            {
                case JumpGapLandingKind.House: House(b, in lip, in body, light); break;
                case JumpGapLandingKind.Deck: Deck(b, in lip, in body, light); break;
                default:
                    Block(b, in lip, in body, light);
                    Rail(b, in lip, in body, light);
                    break;
            }
        }

        // The accent of a section: red among the lights, else the blue of the pennants
        private static void Accent(ModelBuilder b, in JumpGapLip lip)
        {
            if (lip.Look == JumpGapLook.Candy) JumpGapArt.Cane(b, 0);
            else JumpGapArt.Cloth(b);
        }

        // Where the boards run: snow packed hard down the middle
        private static void Strip(ModelBuilder b, in Body body)
        {
            JumpGapLanding l = body.Landing;
            b.Paint("JumpGapPacked", JumpGapArt.PackedColor, 0.25f);
            double half = l.Half * 0.55;
            Strip(b, in body, l.From + 0.35 * l.Bank, l.Near, half, 0.02f);
            Strip(b, in body, l.Near, l.TopEnd - 0.3, half, 0.02f);
        }

        // A line across the near edge, to see from the air how far it is and how high
        private static void NearEdge(ModelBuilder b, in JumpGapLip lip, in Body body)
        {
            Accent(b, in lip);
            Strip(b, in body, body.Landing.Near, body.Landing.Near + 0.14, body.Landing.Half, 0.035f);
        }

        // Pieces of a line along the landing's middle, from one place to another
        private static Vec3 OnRail(in Body body, double along, float under)
        {
            return body.Frame.At(along, 0, (body.Landing.Kind == JumpGapLandingKind.Block ? body.RailOf(along) : body.TopY(along)) - under);
        }

        private static void Rail(ModelBuilder b, in JumpGapLip lip, in Body body, bool light)
        {
            JumpGapLanding l = body.Landing;
            bool block = l.Kind == JumpGapLandingKind.Block, candy = lip.Look == JumpGapLook.Candy, log = lip.Look == JumpGapLook.Logs;
            double bend = block ? l.TopEnd - JumpGapLanding.RailLap : l.Near + JumpGapLanding.RailFoot, from = block ? bend : l.Near - 0.4;
            float thick = log ? LogRadius : PipeRadius;
            int sides = log ? light ? 6 : 8 : light ? 5 : 6;

            if (candy)
            {
                // Red and white by turns, as the lip's posts are
                int bands = block ? light ? 5 : 9 : light ? 9 : 15;
                for (int i = 0; i < bands; i++)
                {
                    double a0 = from + (l.Far - from) * i / bands, a1 = from + (l.Far - from) * (i + 1) / bands;
                    if (!block && a0 < bend && a1 > bend) a1 = bend;
                    if (!block && i > 0 && from + (l.Far - from) * (i - 1) / bands < bend && a0 > bend) a0 = bend;
                    JumpGapArt.Cane(b, i);
                    b.Tube(Rung(in body, a0, thick), Rung(in body, a1, thick), thick, thick, sides, i == 0, i == bands - 1);
                }
            }
            else
            {
                if (log) b.Paint("JumpGapBark", JumpGapArt.BarkColor, 0.1f);
                else b.Paint("JumpGapPole", JumpGapArt.PoleColor, 0.5f);
                if (!block) b.Tube(Rung(in body, from, thick), Rung(in body, bend, thick), thick * 0.97f, thick, sides, true, false);
                b.Tube(Rung(in body, bend, thick), Rung(in body, l.Far, thick), thick, thick * 0.95f, sides, block && !log, !log);
                if (log)
                {
                    // Its cut ends
                    b.Paint("JumpGapCut", JumpGapArt.CutColor, 0.15f);
                    Vec3 end = Rung(in body, l.Far, thick), on = (end - Rung(in body, l.Far - 1, thick)).Normalized() * 0.02f;
                    b.Tube(end, end + on, thick * 0.92f, thick * 0.92f, sides, false, true);
                    if (block)
                    {
                        Vec3 first = Rung(in body, bend, thick), back = (first - Rung(in body, bend + 1, thick)).Normalized() * 0.02f;
                        b.Tube(first + back, first, thick * 0.96f, thick * 0.96f, sides, true, false);
                    }
                }
            }

            // A sleeve in the accent round it where it has come out of the snow
            if (!block && !candy)
            {
                Accent(b, in lip);
                b.Tube(Rung(in body, l.Near + 1.6, thick), Rung(in body, l.Near + 2.5, thick), thick + 0.035f, thick + 0.035f, sides, true, true);
            }

            // What holds it up
            double legsFrom = block ? l.TopEnd + 1.6 : bend + 0.2, legsTo = l.Far - 0.7;
            int legs = block ? 3 : light ? 4 : 5;
            for (int i = 0; i < legs; i++)
            {
                double along = legsFrom + (legsTo - legsFrom) * i / (legs - 1);
                Vec3 at = Rung(in body, along, thick);
                float snow = body.Frame.Snow(along, 0) - 0.3f, high = at.Y - snow;
                if (log)
                {
                    // Two short logs crossed under it
                    b.Paint("JumpGapBark", JumpGapArt.BarkColor, 0.1f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vec3 foot = body.Frame.At(along + 0.12 * side, side * Math.Min(0.75, high * 0.6), snow), top = body.Frame.At(along + 0.12 * side, -side * 0.3, at.Y + 0.04f);
                        b.Tube(foot, top, 0.1f, 0.09f, light ? 4 : 5, false, !light);
                    }
                    continue;
                }
                if (candy) JumpGapArt.Cane(b, 1);
                else b.Paint("JumpGapPole", JumpGapArt.PoleColor, 0.5f);
                b.Tube(new Vec3(at.X, snow, at.Z), at, 0.055f, 0.055f, light ? 4 : 5, false, false);
                if (lip.Look != JumpGapLook.SnowBank) continue;
                // Frozen into a block of ice
                JumpGapArt.Ice(b, false);
                b.Push().Translate(at.X, snow + 0.36f, at.Z).RotateY(Yaw(in lip)).Box(0.42f, 0.4f, 0.42f).Pop();
            }
        }

        // The middle of what is ground, the line being its top
        private static Vec3 Rung(in Body body, double along, float thick)
        {
            // Before its foot it goes on down under the snow
            if (along >= body.Landing.Near || body.Landing.Kind == JumpGapLandingKind.Block) return OnRail(in body, along, thick);
            Vec3 near = OnRail(in body, body.Landing.Near, thick);
            return body.Frame.At(along, 0, near.Y - 0.35f);
        }

        // Snow shovelled up at both sides of where a rail begins
        private static void Heaps(ModelBuilder b, in Body body)
        {
            JumpGapArt.Snow(b);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 at = body.Frame.OnSnow(body.Landing.Near + 0.5, side * 0.62, -0.05);
                b.Push().Translate(at.X, at.Y, at.Z).Scale(1f, 0.55f, 1.5f).Ball(0.42f, 1).Pop();
            }
        }

        private static float Yaw(in JumpGapLip lip) => (float)(Math.Atan2(lip.DirX, lip.DirZ) * 180.0 / Math.PI);

        // ---------------------------------------------------------------- a house

        // The overhang of its snow, and how thick that lies (m)
        private const double Eave = 0.16;
        private const float Thick = 0.32f;

        private static void House(ModelBuilder b, in JumpGapLip lip, in Body body, bool light)
        {
            JumpGapLanding l = body.Landing;
            bool candy = lip.Look == JumpGapLook.Candy, logs = lip.Look == JumpGapLook.Logs, stone = !candy && (lip.Section == CourseSection.Couloir || lip.Section == CourseSection.Cliffs);
            JumpGapArt.Snow(b);
            Slopes(b, in body, 0f, 1f);
            BankSides(b, in body);
            Slab(b, in body, Thick, true);

            if (candy) JumpGapArt.Cane(b, 1);
            else if (stone) b.Paint("JumpGapStone", StoneColor, 0.15f);
            else b.Paint("JumpGapBark", JumpGapArt.BarkColor, 0.1f);
            Sides(b, in body, l.Near, l.TopEnd - Eave, Eave, Thick - 0.02f, 0.3f);
            End(b, in body, Thick - 0.02f, 0.3f, Eave);

            // Logs lying on one another, or posts at its corners
            for (int side = -1; side <= 1; side += 2)
            {
                double across = side * (l.Half - Eave);
                if (logs && !stone)
                {
                    int rows = light ? 2 : 4;
                    b.Paint("JumpGapPlank", PlankColor, 0.1f);
                    for (int i = 0; i < rows; i++)
                    {
                        float under = Thick + 0.25f + i * (float)(l.NearTop - Thick - 0.3) / rows;
                        b.Tube(body.Frame.At(l.Near + 0.1, across, body.TopY(l.Near + 0.1) - under), body.Frame.At(l.TopEnd + 0.12, across, body.TopY(l.TopEnd) - under), 0.07f, 0.07f, 4, false, true);
                    }
                    continue;
                }
                if (candy) JumpGapArt.Cane(b, 0);
                else b.Paint("JumpGapSeam", JumpGapArt.SeamColor, 0.3f);
                for (int i = 0; i < 2; i++)
                {
                    double along = i == 0 ? l.Near + 0.4 : l.TopEnd - Eave;
                    float top = body.TopY(along) - Thick, foot = body.Frame.Snow(along, across) - 0.3f;
                    b.Tube(body.Frame.At(along, across, foot), body.Frame.At(along, across, top), 0.13f, 0.13f, light ? 4 : 6, false, false);
                }
            }

            // A door on the side one rides past, and warm windows
            double door = l.Near + (l.TopEnd - l.Near) * 0.3;
            if (candy) b.Paint("JumpGapDoor", DoorGreen, 0.3f);
            else if (stone) JumpGapArt.Cane(b, 0);
            else b.Paint("JumpGapPlank", PlankColor, 0.1f);
            Pane(b, in body, l.WaySide, door, 0.55, 0f, 1.75f);
            b.Paint("JumpGapWindow", WindowColor, WindowGlow, 0.6f);
            Pane(b, in body, l.WaySide, l.Near + (l.TopEnd - l.Near) * 0.55, stone ? 0.35 : 0.5, 0.95f, 1.65f);
            Pane(b, in body, l.WaySide, l.Near + (l.TopEnd - l.Near) * 0.82, stone ? 0.35 : 0.5, 0.95f, 1.65f);
            if (light) return;
            Pane(b, in body, -l.WaySide, l.Near + (l.TopEnd - l.Near) * 0.35, 0.45, 0.95f, 1.65f);
            Pane(b, in body, -l.WaySide, l.Near + (l.TopEnd - l.Near) * 0.7, 0.45, 0.95f, 1.65f);
        }

        // A flat piece on a side wall, half wide, between two heights over the snow, and never up under the eaves
        private static void Pane(ModelBuilder b, in Body body, int side, double along, double half, float from, float to)
        {
            double across = side * (body.Landing.Half - Eave + 0.09);
            float snow = body.Frame.Snow(along, across), top = Math.Min(snow + to, body.TopY(along) - Thick - 0.12f), foot = from <= 0f ? snow - 0.3f : Math.Min(snow + from, top - 0.4f);
            JumpGapArt.Quad(b, body.Frame.At(along - half, across, foot), body.Frame.At(along - half, across, top), body.Frame.At(along + half, across, top), body.Frame.At(along + half, across, foot),
                Outward(in body, side));
            // Its two edges, or it would seem to hang in the air from ahead and from behind
            double inside = side * (body.Landing.Half - Eave);
            Vec3 ahead = Ahead(in body);
            for (int end = -1; end <= 1; end += 2)
            {
                double at = along + end * half;
                JumpGapArt.Quad(b, body.Frame.At(at, across, foot), body.Frame.At(at, across, top), body.Frame.At(at, inside, top), body.Frame.At(at, inside, foot), ahead * end);
            }
        }

        // The sides of a bank where it is too high to run out
        private static void BankSides(ModelBuilder b, in Body body) => Sides(b, in body, body.Landing.From, body.Landing.Near, 0, 0f, 0.3f);

        // The snow on top as thick as it is, all round its edge; with what is seen of it from below where it hangs over
        private static void Slab(ModelBuilder b, in Body body, float thick, bool eaves)
        {
            JumpGapLanding l = body.Landing;
            Vec3 ahead = Ahead(in body);
            for (int side = -1; side <= 1; side += 2)
            {
                JumpGapArt.Quad(b, Edge(in body, l.Near, side), Edge(in body, l.TopEnd, side), Edge(in body, l.TopEnd, side, thick), Edge(in body, l.Near, side, thick), Outward(in body, side));
                if (!eaves) continue;
                double inside = side * (l.Half - Eave);
                JumpGapArt.Quad(b, Edge(in body, l.Near, side, thick), Edge(in body, l.TopEnd, side, thick), body.Frame.At(l.TopEnd, inside, body.TopY(l.TopEnd) - thick),
                    body.Frame.At(l.Near, inside, body.TopY(l.Near) - thick), new Vec3(0f, -1f, 0f));
            }
            JumpGapArt.Quad(b, Edge(in body, l.TopEnd, -1), Edge(in body, l.TopEnd, 1), Edge(in body, l.TopEnd, 1, thick), Edge(in body, l.TopEnd, -1, thick), ahead);
        }

        // ---------------------------------------------------------------- a deck

        private static void Deck(ModelBuilder b, in JumpGapLip lip, in Body body, bool light)
        {
            JumpGapLanding l = body.Landing;
            JumpGapArt.Snow(b);
            Slopes(b, in body, 0f, lip.Look == JumpGapLook.Logs ? 1f : 0.55f);
            switch (lip.Look)
            {
                case JumpGapLook.Candy: JumpGapArt.Cane(b, 0); break;
                case JumpGapLook.SnowBank: JumpGapArt.Ice(b, false); break;
                case JumpGapLook.WindLip: b.Paint("JumpGapSeam", JumpGapArt.SeamColor, 0.3f); break;
            }
            if (lip.Look != JumpGapLook.Logs) Slopes(b, in body, 0.55f, 1f);
            if (lip.Look == JumpGapLook.SnowBank) JumpGapArt.Ice(b, true);
            End(b, in body, 0f, 0.3f);

            if (lip.Look == JumpGapLook.Candy)
            {
                // Presents side by side: a white ribbon over each
                JumpGapArt.Cane(b, 1);
                int boxes = light ? 3 : 4;
                for (int i = 0; i < boxes; i++) Ribbon(b, in body, l.Near + (l.TopEnd - l.Near) * (i + 0.5) / boxes);
            }
            else if (lip.Look == JumpGapLook.Logs)
            {
                // Its logs lie across, and their ends stick out of the snow
                int logs = light ? 4 : 8;
                for (int i = 0; i < logs; i++)
                {
                    double along = l.Near + (l.TopEnd - l.Near) * (i + 0.6) / logs;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float up = body.TopY(along) - 0.42f;
                        Vec3 inner = body.Frame.At(along, side * l.Half, up), end = body.Frame.At(along, side * (l.Half + 0.72 + 0.12 * (i & 1)), up);
                        LogEnd(b, inner, end, 0.17f, light);
                    }
                }
            }
        }

        // A band across it and down its slopes
        private static void Ribbon(ModelBuilder b, in Body body, double along)
        {
            JumpGapLanding l = body.Landing;
            const double half = 0.17;
            Strip(b, in body, along - half, along + half, l.Half, 0.04f);
            var up = new Vec3(0f, 0.04f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 off = up + Outward(in body, side) * 0.04f;
                JumpGapArt.Quad(b, Edge(in body, along - half, side) + up, Edge(in body, along + half, side) + up, Out(in body, along + half, side, JumpGapLanding.DeckSide) + off,
                    Out(in body, along - half, side, JumpGapLanding.DeckSide) + off, Outward(in body, side) + Vec3.Up);
            }
        }

        private static void LogEnd(ModelBuilder b, Vec3 from, Vec3 to, float thick, bool light)
        {
            b.Paint("JumpGapBark", JumpGapArt.BarkColor, 0.1f);
            b.Tube(from, to, thick, thick, light ? 5 : 6, false, false);
            b.Paint("JumpGapCut", JumpGapArt.CutColor, 0.15f);
            b.Tube(to, to + (to - from).Normalized() * 0.015f, thick * 0.95f, thick * 0.95f, light ? 5 : 6, false, true);
        }

        // ---------------------------------------------------------------- a block

        private static void Block(ModelBuilder b, in JumpGapLip lip, in Body body, bool light)
        {
            JumpGapLanding l = body.Landing;
            const float snow = 0.2f;
            JumpGapArt.Snow(b);
            Slopes(b, in body, 0f, 1f);
            BankSides(b, in body);
            Slab(b, in body, snow, false);

            switch (lip.Look)
            {
                case JumpGapLook.Candy: JumpGapArt.Cane(b, 0); break;
                case JumpGapLook.Logs: b.Paint("JumpGapBark", JumpGapArt.BarkColor, 0.1f); break;
                case JumpGapLook.SnowBank: JumpGapArt.Ice(b, false); break;
                default: b.Paint("JumpGapPacked", JumpGapArt.PackedColor, 0.25f); break;
            }
            const double inset = 0.05;
            Sides(b, in body, l.Near, l.TopEnd - inset, inset, snow, 0.3f);
            End(b, in body, snow, 0.3f, inset);

            float high = (float)l.NearTop - snow;
            for (int side = -1; side <= 1; side += 2)
            {
                double across = side * (l.Half - inset);
                switch (lip.Look)
                {
                    case JumpGapLook.Candy:
                        // One long present: a ribbon round it at every third
                        JumpGapArt.Cane(b, 1);
                        for (int i = 0; i < 3; i++) Band(b, in body, side, l.Near + (l.TopEnd - l.Near) * (i + 0.5) / 3, 0.17, across);
                        break;
                    case JumpGapLook.Logs:
                        int rows = light ? 2 : 4;
                        for (int i = 0; i < rows; i++)
                        {
                            float under = snow + high * (i + 0.5f) / rows, thick = Math.Min(0.2f, 0.5f * high / rows);
                            LogEnd(b, body.Frame.At(l.Near + 0.05, across, body.TopY(l.Near + 0.05) - under), body.Frame.At(l.TopEnd + 0.12 + 0.1 * (i & 1), across, body.TopY(l.TopEnd) - under), thick, light);
                        }
                        break;
                    default:
                        // The cuts between the blocks it was sawn from
                        if (light) break;
                        JumpGapArt.Ice(b, true);
                        for (int i = 1; i < 5; i++) Band(b, in body, side, l.Near + (l.TopEnd - l.Near) * i / 5, 0.04, across);
                        break;
                }
            }
        }

        // An upright band on one of its sides, from the snow on top of it down
        private static void Band(ModelBuilder b, in Body body, int side, double along, double half, double across)
        {
            double off = across + side * 0.03;
            float top0 = body.TopY(along - half) - 0.02f, top1 = body.TopY(along + half) - 0.02f;
            JumpGapArt.Quad(b, body.Frame.At(along - half, off + side * 0.04, top0), body.Frame.At(along + half, off + side * 0.04, top1), body.Frame.At(along + half, off + side * 0.04, body.Frame.Snow(along, off) - 0.2f),
                body.Frame.At(along - half, off + side * 0.04, body.Frame.Snow(along, off) - 0.2f), Outward(in body, side));
        }

        #endregion
    }
}
