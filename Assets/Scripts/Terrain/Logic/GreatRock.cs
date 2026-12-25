using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a great rock is (GreatRock). New ones go at the end: the numbers are dice.</summary>
    public enum GreatRockKind
    {
        /// <summary>The Great Table: a red and cream mesa in three steps, to ride onto at its upper end and hop down.</summary>
        Table = 0,
        /// <summary>The Bridge: a natural arch of golden rock, wide and high enough to ride under at any speed.</summary>
        Bridge = 1,
        /// <summary>The Narrows: a long canyon between two striped walls, with a boulder or two stuck fast overhead.</summary>
        Narrows = 2,
        /// <summary>The Prow: a dark head of stone that scowls up the hill, with a ledge past its cheek that ends in a hop.</summary>
        Prow = 3,
        /// <summary>The Spire: a needle of black and orange rock higher than anything else on the mountain, with a path of snow winding up it.</summary>
        Spire = 4,
        /// <summary>The Eye: two green towers that lean together over a tall gate, and hold a great round stone between them that looks up the hill.</summary>
        Eye = 5,
        /// <summary>The Organ: a hall of basalt pipes, to ride through under a roof of hanging ones.</summary>
        Organ = 6,
        /// <summary>The Toadstool: a red cap as wide as a house is long, balanced on a stalk, with room to ride all round under its brim.</summary>
        Toadstool = 7
    }

    /// <summary>
    /// One of the few very big rocks (GreatRockLayout): landmarks four times a crag's size, each something to do as well as to
    /// look at. Its ground is a crag's (Shape), so all that is asked of a crag can be asked of it: pointed uphill or level
    /// with the snow there, one body or a pair with the way through between them, and a clear landing under the ones that are ridden.
    /// </summary>
    public struct GreatRock
    {
        /// <summary>How many kinds there are.</summary>
        public const int Kinds = 8;

        public GreatRockKind Kind;
        public Crag Shape;

        /// <summary>
        /// The Toadstool's cap reaches this much further out than its stalk (m), 0 for the others: free to ride under, but nothing may grow or be built there.
        /// </summary>
        public double Brim;

        /// <summary>The Prow's ledge is on this side of it (-1 or 1 across), and this wide (m); down the Spire's and the Toadstool's lie the coins.</summary>
        public int Side;
        public const double LedgeWide = 7;

        /// <summary>The hops from step to step of the Table and off its end, at the most, and the one off the Prow's ledge (m).</summary>
        public const double MostStep = 5.4, MostTableHop = 8, MostProwHop = 7.5;

        /// <summary>A great deck falls by this much a metre at the least.</summary>
        public const double LeastFall = 0.07;

        // How far down the Table its steps are, as shares of its length, and how the height there is to lose is shared between the three hops
        private const double FirstStep = 0.37, SecondStep = 0.69, StepShare = 0.28;

        // The Prow's ledge ends this far down it, as a share of its length
        private const double LedgeEnd = 0.62;

        /// <summary>The coins beside a rock of one body lie this far off it (m): the Spire's close to its flank, the Toadstool's further out under the brim.</summary>
        public const double FlankCoins = 3.4, BrimCoins = 5.5;

        /// <summary>True for the two that are ridden over.</summary>
        public static bool IsRidden(GreatRockKind kind) => kind == GreatRockKind.Table || kind == GreatRockKind.Prow;

        /// <summary>How far down the rock the last of its deck ends (m), 0 for one without.</summary>
        public static double DeckEnd(GreatRockKind kind, double length)
        {
            return kind == GreatRockKind.Table ? length : kind == GreatRockKind.Prow ? Math.Round(LedgeEnd * length) : 0;
        }

        /// <summary>
        /// The decks, laid from the snow the rock is really given; null for one without. On the Table they are the
        /// whole of its top; on the Prow a ledge down one side, along the outline's edge.
        /// </summary>
        public CragDeck DeckOn(Func<double, double, double> snow)
        {
            double top, fall, drop;
            if (Kind == GreatRockKind.Table)
            {
                top = snow(Shape.X, Shape.Z);
                fall = top - snow(Shape.X, Shape.Z + Shape.Length);
                drop = Math.Max(0, Math.Min(2 * MostStep + MostTableHop, fall - LeastFall * Shape.Length));
                double a = (fall - drop) / Shape.Length, step = Math.Min(MostStep, StepShare * drop), one = Math.Round(FirstStep * Shape.Length), two = Math.Round(SecondStep * Shape.Length);
                return new CragDeck(in Shape, snow, new[]
                {
                    new CragDeck.Flight { From = 0, To = one, Y = top, Fall = a },
                    new CragDeck.Flight { From = one, To = two, Y = top - a * one - step, Fall = a },
                    new CragDeck.Flight { From = two, To = Shape.Length, Y = top - a * two - 2 * step, Fall = a }
                });
            }
            if (Kind != GreatRockKind.Prow) return null;

            Crag shape = Shape;
            int side = Side;
            double end = DeckEnd(Kind, Shape.Length), under = Shape.X + side * (Shape.HalfWidth - 0.5 * LedgeWide);
            top = snow(Shape.X, Shape.Z);
            fall = top - snow(under, Shape.Z + end);
            drop = Math.Max(0, Math.Min(MostProwHop, fall - LeastFall * end));
            double Inner(double u) => side * (shape.HalfWidthAt(u) - LedgeWide);
            double Outer(double u) => side * shape.HalfWidthAt(u);
            return new CragDeck(in Shape, snow, new[] { new CragDeck.Flight { To = end, Y = top, Fall = (fall - drop) / end } },
                u => Math.Min(Inner(u), Outer(u)), u => Math.Max(Inner(u), Outer(u)));
        }

        /// <summary>Gives the rock its kind's measures. size, shape and more are rolls of 0 to 1.</summary>
        public void Measure(double size, double shape, double more)
        {
            Crag c = Shape;
            Brim = 0;
            c.LegOffset = c.Mouth = c.Stern = c.Landing = c.LandingFrom = c.LandingX = c.LandingHalf = 0;
            switch (Kind)
            {
                case GreatRockKind.Table:
                    c.Length = 114 + 6 * shape;
                    c.HalfWidth = 17 + more;
                    c.Height = 9;
                    c.Mouth = 5.5;
                    c.Stern = 10;
                    c.Landing = 46;
                    c.LandingFrom = c.Length;
                    c.LandingHalf = 13;
                    break;
                case GreatRockKind.Bridge:
                    c.Length = 62 + 4 * shape;
                    c.HalfWidth = 10 + 0.5 * more;
                    c.Height = 28 + 6 * size;
                    c.LegOffset = c.HalfWidth + 13;
                    break;
                case GreatRockKind.Narrows:
                    c.Length = 116 + 8 * shape;
                    c.HalfWidth = 9 + more;
                    c.Height = 26 + 8 * size;
                    c.LegOffset = c.HalfWidth + 7;
                    break;
                case GreatRockKind.Spire:
                    c.Length = 114 + 6 * shape;
                    c.HalfWidth = 15 + more;
                    c.Height = 112 + 18 * size;
                    break;
                case GreatRockKind.Eye:
                    c.Length = 62 + 4 * shape;
                    c.HalfWidth = 9 + 0.5 * more;
                    c.Height = 70 + 8 * size;
                    c.LegOffset = c.HalfWidth + 9.5;
                    break;
                case GreatRockKind.Organ:
                    c.Length = 112 + 8 * shape;
                    c.HalfWidth = 10 + more;
                    c.Height = 62 + 8 * size;
                    c.LegOffset = c.HalfWidth + 8.5;
                    break;
                case GreatRockKind.Toadstool:
                    c.Length = 74 + 6 * shape;
                    c.HalfWidth = 10 + 0.5 * more;
                    c.Height = 37 + 5 * size;
                    Brim = 13;
                    break;
                default:
                    c.Length = 100 + 8 * shape;
                    c.HalfWidth = 15 + more;
                    c.Height = 48 + 10 * size;
                    c.Mouth = 3.5;
                    c.LandingFrom = DeckEnd(Kind, c.Length);
                    c.Landing = 56;
                    c.LandingX = Side * (c.HalfWidth - 0.5 * LedgeWide + 1);
                    c.LandingHalf = 5.5;
                    break;
            }
            Shape = c;
        }

        /// <summary>
        /// The coins that lead down it or through it, as places in its own space: across from Shape.X and down from Shape.Z.
        /// </summary>
        public void Coins(List<(double Across, double Down)> output)
        {
            const double spacing = 7;
            switch (Kind)
            {
                case GreatRockKind.Table:
                    // Three to a step, from side to side
                    double one = Math.Round(FirstStep * Shape.Length), two = Math.Round(SecondStep * Shape.Length);
                    Line(output, 0, 8, 0, one - 6, 5);
                    Line(output, -4, one + 14, 4, two - 4, 3);
                    Line(output, 4, two + 14, -3, Shape.Length - 5, 3);
                    break;
                case GreatRockKind.Bridge:
                    Line(output, 0, 0.5 * Shape.Length - 2.5 * spacing, 0, 0.5 * Shape.Length + 2.5 * spacing, 6);
                    break;
                case GreatRockKind.Narrows:
                    // Weaving, but never near a wall
                    for (int k = 0; k < 14; k++) output.Add((2.6 * Math.Sin(k * 0.75), 8 + (Shape.Length - 16) * k / 13));
                    break;
                case GreatRockKind.Eye:
                    Line(output, 0, 6, 0, Shape.Length - 6, 8);
                    break;
                case GreatRockKind.Organ:
                    // Up and down the hall from side to side, in a wider swing than the Narrows leaves room for
                    for (int k = 0; k < 15; k++) output.Add((4.4 * Math.Sin(k * 0.62), 6 + (Shape.Length - 12) * k / 14));
                    break;
                case GreatRockKind.Spire:
                    for (int k = 0; k < 16; k++) Beside(output, 3 + (Shape.Length - 10) * k / 15, FlankCoins);
                    break;
                case GreatRockKind.Toadstool:
                    for (int k = 0; k < 12; k++) Beside(output, 4 + (Shape.Length - 8) * k / 11, BrimCoins);
                    break;
                default:
                    double end = DeckEnd(Kind, Shape.Length);
                    for (double u = 8; u <= end - 3; u += spacing) output.Add((Side * (Shape.HalfWidthAt(u) - 0.45 * LedgeWide), u));
                    break;
            }
        }

        // A coin so many metres off its flank, u metres down it
        private void Beside(List<(double Across, double Down)> output, double u, double off) => output.Add((Side * (Shape.HalfWidthAt(u) + off), u));

        private static void Line(List<(double Across, double Down)> output, double fromA, double fromU, double toA, double toU, int count)
        {
            for (int k = 0; k < count; k++)
            {
                double t = k / (double)(count - 1);
                output.Add((fromA + (toA - fromA) * t, fromU + (toU - fromU) * t));
            }
        }
    }
}
