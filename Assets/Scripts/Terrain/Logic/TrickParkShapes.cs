using System;
using System.Collections.Generic;
using Shredsquatch.Art;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// The shapes of what a rider rides in the trick park, for its art and its colliders alike, so
    /// that the two never part: the kickers' curved decks, the boxes' profiles, the rails' lines and
    /// the banks of the wallrides and the spine. Everything comes out in a chunk's own frame: ground gives
    /// the snow's height there at a course x and z. Metres and degrees; engine-free.
    /// </summary>
    public static class TrickParkShapes
    {
        // ---- Kickers (by size: 0 small, 1 medium, 2 large) -------------------------------------

        /// <summary>A kicker's deck is this many straight pieces of one length, each steeper than the last.</summary>
        public const int DeckPieces = 4;

        /// <summary>A kicker's sides run out this far for each metre they stand over the snow (40 degrees).</summary>
        public const double FlareRun = 1.2;

        /// <summary>The deck starts, and every side ends, this far under the snow (m).</summary>
        public const double Bury = 0.08;

        private static readonly double[] Widths = { 7, 8, 10 };
        private static readonly double[] PieceLength = { 1.6, 2.0, 2.4 };

        // Each piece's rise over level (degrees): the first leaves the slope's 11 degrees down gently
        private static readonly double[][] PieceAngles =
        {
            new double[] { -3, 4, 10, 16 },
            new double[] { -3, 5, 13, 20 },
            new double[] { -3, 6, 15, 24 }
        };

        /// <summary>The width of a kicker's deck (m).</summary>
        public static double KickerWidth(int size) => Widths[size];

        /// <summary>The rise of the deck's last piece, at the lip (degrees).</summary>
        public static double LipAngle(int size) => PieceAngles[size][DeckPieces - 1];

        /// <summary>The deck's length along itself (m).</summary>
        public static double DeckLength(int size) => PieceLength[size] * DeckPieces;

        /// <summary>From the deck's first edge to its lip, across the ground (m).</summary>
        public static double DeckRun(int size)
        {
            double run = 0;
            for (int i = 0; i < DeckPieces; i++) run += PieceLength[size] * Math.Cos(PieceAngles[size][i] * Math.PI / 180);
            return run;
        }

        /// <summary>The lip's height over the deck's first edge (m).</summary>
        public static double DeckRise(int size)
        {
            double rise = 0;
            for (int i = 0; i < DeckPieces; i++) rise += PieceLength[size] * Math.Sin(PieceAngles[size][i] * Math.PI / 180);
            return rise;
        }

        /// <summary>The lip's height over the park's bare slope under it (m).</summary>
        public static double LipOverSnow(int size)
        {
            return DeckRise(size) + CourseMap.TrickParkGrade * DeckRun(size) - Bury;
        }

        /// <summary>One cross cut of a kicker: its deck's two edges and the feet of its sides.</summary>
        public struct Cut
        {
            public Vec3 Left, Right, LeftFoot, RightFoot;
        }

        /// <summary>
        /// A kicker's cuts from its first edge down to its lip (DeckPieces + 1 of them), in the frame
        /// whose origin is at course (originX, originZ). item is a Kicker: its anchor is the lip's middle.
        /// </summary>
        public static Cut[] Kicker(in TrickParkItem item, double originX, double originZ, Func<double, double, float> ground)
        {
            int size = item.Size;
            double yaw = item.Yaw * Math.PI / 180, dx = Math.Sin(yaw), dz = Math.Cos(yaw);
            double half = Widths[size] * 0.5, run = DeckRun(size);
            double along = -run;
            double y = ground(item.X - dx * run, item.Z - dz * run) - Bury;

            var cuts = new Cut[DeckPieces + 1];
            for (int i = 0; i <= DeckPieces; i++)
            {
                double x = item.X + dx * along, z = item.Z + dz * along;
                cuts[i] = new Cut
                {
                    Left = At(x - dz * half, y, z + dx * half, originX, originZ),
                    Right = At(x + dz * half, y, z - dx * half, originX, originZ),
                    LeftFoot = Foot(x - dz * half, z + dx * half, -dz, dx, y, originX, originZ, ground),
                    RightFoot = Foot(x + dz * half, z - dx * half, dz, -dx, y, originX, originZ, ground)
                };
                if (i == DeckPieces) break;
                double a = PieceAngles[size][i] * Math.PI / 180;
                along += PieceLength[size] * Math.Cos(a);
                y += PieceLength[size] * Math.Sin(a);
            }
            return cuts;
        }

        // Where a side that falls away from (x, z) at height y along (ux, uz) goes under the snow
        private static Vec3 Foot(double x, double z, double ux, double uz, double y, double originX, double originZ, Func<double, double, float> ground)
        {
            double stand = Math.Max(0, y - ground(x, z));
            double reach = stand * FlareRun;
            // Once more from there, for snow that is not level across
            stand = Math.Max(0, y - ground(x + ux * reach, z + uz * reach));
            reach = Math.Max(0.05, stand * FlareRun);
            double fx = x + ux * reach, fz = z + uz * reach;
            return At(fx, Math.Min(y, ground(fx, fz)) - Bury, fz, originX, originZ);
        }

        private static Vec3 At(double x, double y, double z, double originX, double originZ)
        {
            return new Vec3((float)(x - originX), (float)y, (float)(z - originZ));
        }

        /// <summary>A kicker as triangles, wound as Unity draws them (three corners each): its deck, its sides and the face under its lip.</summary>
        public static void KickerSolid(Cut[] cuts, List<Vec3> triangles)
        {
            for (int i = 0; i + 1 < cuts.Length; i++)
            {
                Cut a = cuts[i], b = cuts[i + 1];
                Quad(triangles, a.Left, b.Left, b.Right, a.Right);
                Quad(triangles, a.LeftFoot, b.LeftFoot, b.Left, a.Left);
                Quad(triangles, a.Right, b.Right, b.RightFoot, a.RightFoot);
            }
            Cut lip = cuts[cuts.Length - 1];
            Quad(triangles, lip.RightFoot, lip.Right, lip.Left, lip.LeftFoot);
        }

        // ---- Boxes ---------------------------------------------------------------------------

        public const int FunBox = 0, LongBox = 1, DownBox = 2, CakeBox = 3, FlatBox = 4;

        /// <summary>The snow cat's row among the boxes: a ramp up over its nose, its roof and its bed in one deck, a ramp off its tail.</summary>
        public const int CatDeck = 5;

        /// <summary>The piece of the snow cat's profile that is the cat itself, between the two ramps.</summary>
        public const int CatBody = 1;

        /// <summary>Half the breadth of a box's deck and of the snow cat's, and the fall of the wings either side of it (degrees).</summary>
        public const double BoxHalfWidth = 0.9;
        public const double CatHalfWidth = 1.5;
        public const double BoxWingAngle = 25;

        /// <summary>Half the breadth of a deck, by its shape (m).</summary>
        public static double BoxHalf(int shape) => shape == CatDeck ? CatHalfWidth : BoxHalfWidth;

        // Each box's profile over the snow under it: metres along, metres up, in pairs
        private static readonly double[][] BoxProfiles =
        {
            new[] { 0, -0.10, 3, 0.70, 15, 0.70, 18, -0.10 },
            new[] { 0, -0.10, 3, 0.80, 22, 0.80 },
            new[] { 0, -0.10, 4, 1.20, 18, 0.35 },
            // The wedding cake: up, level, up again, level, and down the same two steps
            new[] { 0, -0.10, 3, 0.70, 10, 0.70, 13, 1.50, 20, 1.50, 23, 0.70, 30, 0.70, 32.5, -0.10 },
            // Forty metres of it
            new[] { 0, -0.10, 3, 0.70, 37, 0.70, 40, -0.10 },
            // The snow cat
            new[] { 0, -0.10, 5.5, 1.60, 11.5, 1.60, 15.5, -0.10 }
        };

        /// <summary>From a box's middle to where its wings go under the snow beside its highest deck (m).</summary>
        public static double BoxFoot(int shape)
        {
            double[] p = BoxProfiles[shape];
            double high = 0;
            for (int i = 1; i < p.Length; i += 2) high = Math.Max(high, p[i]);
            return BoxHalf(shape) + high / Math.Tan(BoxWingAngle * Math.PI / 180);
        }

        /// <summary>How far a box runs (m).</summary>
        public static double BoxLength(int shape) => BoxProfiles[shape][BoxProfiles[shape].Length - 2];

        /// <summary>The number of straight pieces in a box's profile.</summary>
        public static int BoxPieces(int shape) => BoxProfiles[shape].Length / 2 - 1;

        /// <summary>Piece i of a box's profile: from (z0, y0) to (z1, y1), in the box's own frame.</summary>
        public static void BoxPiece(int shape, int i, out float z0, out float y0, out float z1, out float y1)
        {
            double[] p = BoxProfiles[shape];
            z0 = (float)p[2 * i];
            y0 = (float)p[2 * i + 1];
            z1 = (float)p[2 * i + 2];
            y1 = (float)p[2 * i + 3];
        }

        /// <summary>The part of a box that is ridden as a slide: past its way up, to where it goes down again.</summary>
        public static void BoxDeck(int shape, out float from, out float to)
        {
            double[] p = BoxProfiles[shape];
            from = (float)p[2];
            int last = p.Length - 2;
            to = (float)(p[last + 1] < 0 ? p[last - 2] : p[last]);
        }

        /// <summary>
        /// Where a box's own frame stands: its origin on the snow at its uphill end (in the frame whose
        /// origin is at course (originX, originZ)) and its pitch, nose down, along the snow to its far end.
        /// </summary>
        public static void BoxSeat(in TrickParkItem item, double originX, double originZ, Func<double, double, float> ground,
            out Vec3 at, out float pitch)
        {
            double h0 = ground(item.X, item.Z), h1 = ground(item.X, item.Z + item.Length);
            at = At(item.X, h0, item.Z, originX, originZ);
            pitch = (float)(Math.Atan2(h0 - h1, item.Length) * 180 / Math.PI);
        }

        // ---- Rails ---------------------------------------------------------------------------

        public const int DownRail = 0, KinkRail = 1, RainbowRail = 2, StairRail = 3, UpRail = 4;

        // Each rail's line over the snow under it: metres along, metres up, in pairs. Every one starts
        // a hand above the snow and is its own way up, so it can be ridden straight onto
        private static readonly double[][] RailLines =
        {
            new[] { 0, 0.10, 4, 0.90, 24, 0.90 },
            new[] { 0, 0.10, 4, 0.95, 12, 0.95, 20, 2.05, 30, 0.85 },
            new[] { 0, 0.10, 4, 1.00, 9, 1.90, 14, 2.25, 19, 2.05, 24, 1.25, 27, 0.70 },
            // Level, down, level, down, like the handrail of two flights of stairs
            new[] { 0, 0.10, 4, 0.90, 11, 2.00, 17, 1.20, 24, 2.20, 32, 0.80 },
            // Away from the slope all the way: off its end is a jump
            new[] { 0, 0.10, 4, 0.90, 14, 1.90, 20, 2.40 }
        };

        /// <summary>How far a rail runs (m).</summary>
        public static double RailLength(int shape) => RailLines[shape][RailLines[shape].Length - 2];

        /// <summary>A rail's riding line, from its uphill end, in the frame whose origin is at course (originX, originZ).</summary>
        public static Vec3[] Rail(in TrickParkItem item, double originX, double originZ, Func<double, double, float> ground)
        {
            double[] line = RailLines[item.Size];
            var points = new Vec3[line.Length / 2];
            for (int i = 0; i < points.Length; i++)
            {
                double z = item.Z + line[2 * i];
                points[i] = At(item.X, ground(item.X, z) + line[2 * i + 1], z, originX, originZ);
            }
            return points;
        }

        // ---- Banks (wallrides and spines) ------------------------------------------------------

        // Across a bank, from its foot (0) to its top (1): shares of its breadth and of its height
        private static readonly double[] BankAcross = { 0, 0.34, 1 };
        private static readonly double[] BankUp = { 0, 0.18, 1 };

        /// <summary>Metres between a bank's cross cuts.</summary>
        public const double BankStep = 2;

        /// <summary>How steep the ridden upper part of a bank is (degrees).</summary>
        public static double BankAngle
        {
            get
            {
                return Math.Atan2((BankUp[2] - BankUp[1]) * TrickParkLayout.BankHeight, (BankAcross[2] - BankAcross[1]) * TrickParkLayout.BankWidth)
                    * 180 / Math.PI;
            }
        }

        /// <summary>The share of its full height a bank stands at, t metres down it: up out of the snow, and for a spine back into it.</summary>
        public static double BankShare(in TrickParkItem item, double t)
        {
            double share = TerrainFeatures.Smooth(0, TrickParkLayout.BankTwist, t);
            if (item.Kind == TrickParkItemKind.Spine) share *= TerrainFeatures.Smooth(0, TrickParkLayout.BankTwist, item.Length - t);
            return share;
        }

        /// <summary>
        /// The cross cuts of one bank, from its uphill end down, three points each: foot, bend and top. side is
        /// +1 for a bank that rises toward +X. A wallride's anchor is its foot; a spine's is its ridge, and side
        /// says which half: the left one rises toward +X.
        /// </summary>
        public static Vec3[][] Bank(in TrickParkItem item, int side, double originX, double originZ, Func<double, double, float> ground)
        {
            int cuts = (int)Math.Round(item.Length / BankStep);
            var bank = new Vec3[cuts + 1][];
            double foot = item.Kind == TrickParkItemKind.Spine ? item.X - side * TrickParkLayout.BankWidth : item.X;
            for (int i = 0; i <= cuts; i++)
            {
                double t = item.Length * i / cuts, z = item.Z + t;
                double height = TrickParkLayout.BankHeight * BankShare(item, t);
                bank[i] = new Vec3[BankAcross.Length];
                for (int k = 0; k < BankAcross.Length; k++)
                {
                    double x = foot + side * BankAcross[k] * TrickParkLayout.BankWidth;
                    // The foot goes under the snow, the rest lies over it
                    bank[i][k] = At(x, ground(x, z) + (k == 0 ? -Bury : 0.02) + height * BankUp[k], z, originX, originZ);
                }
            }
            return bank;
        }

        /// <summary>A bank's ridden face as triangles, wound to face up; and, for one that ends at its full height, the face across its end.</summary>
        public static void BankDeck(Vec3[][] bank, int side, List<Vec3> triangles)
        {
            for (int i = 0; i + 1 < bank.Length; i++)
            {
                for (int k = 0; k + 1 < bank[i].Length; k++)
                {
                    if (side > 0) Quad(triangles, bank[i][k], bank[i + 1][k], bank[i + 1][k + 1], bank[i][k + 1]);
                    else Quad(triangles, bank[i][k + 1], bank[i + 1][k + 1], bank[i + 1][k], bank[i][k]);
                }
            }
        }

        /// <summary>
        /// The upright back of a wallride: from its top edge straight down into the snow, wound to face away
        /// from the bank, and the triangle that closes its downhill end.
        /// </summary>
        public static void BankBack(in TrickParkItem item, Vec3[][] bank, double originX, double originZ, Func<double, double, float> ground, List<Vec3> triangles)
        {
            for (int i = 0; i + 1 < bank.Length; i++)
            {
                Vec3 a = bank[i][2], b = bank[i + 1][2];
                Vec3 a0 = Under(a, originX, originZ, ground), b0 = Under(b, originX, originZ, ground);
                if (item.Side > 0) Quad(triangles, a0, a, b, b0);
                else Quad(triangles, b0, b, a, a0);
            }

            Vec3[] end = bank[bank.Length - 1];
            for (int k = 0; k + 1 < end.Length; k++)
            {
                Vec3 a = end[k], b = end[k + 1];
                Vec3 a0 = Under(a, originX, originZ, ground), b0 = Under(b, originX, originZ, ground);
                if (item.Side > 0) Quad(triangles, b0, b, a, a0);
                else Quad(triangles, a0, a, b, b0);
            }
        }

        private static Vec3 Under(Vec3 p, double originX, double originZ, Func<double, double, float> ground)
        {
            return new Vec3(p.X, Math.Min(p.Y, ground(originX + p.X, originZ + p.Z)) - 0.3f, p.Z);
        }

        // Two triangles, clockwise seen from the front as Unity draws them: the normal is (b - a) x (c - a)
        private static void Quad(List<Vec3> triangles, Vec3 a, Vec3 b, Vec3 c, Vec3 d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }

        /// <summary>
        /// The takeoffs along a bank's top cover the part of it that stands near its full height, from
        /// BankFrom metres down it to BankTo, in lengths of about BankZone so that they follow its fall.
        /// </summary>
        public const double BankFrom = TrickParkLayout.BankTwist * 0.6;
        public const double BankZone = 6;

        /// <summary>Where a bank's takeoffs end, in metres down it: a wallride's at its end, a spine's before it sinks back.</summary>
        public static double BankTo(in TrickParkItem item)
        {
            return item.Kind == TrickParkItemKind.Spine ? item.Length - BankFrom : item.Length;
        }

        /// <summary>The number of takeoffs along one side of a bank.</summary>
        public static int BankZones(in TrickParkItem item)
        {
            return Math.Max(1, (int)Math.Round((BankTo(item) - BankFrom) / BankZone));
        }

        // ---- What an item comes to ------------------------------------------------------------

        /// <summary>
        /// How many pieces of an item the terrain adds one by one (TrickParkBuilder.AddPending): its fence
        /// box, pads, takeoffs, box or rail, stump, barrel. Its share of a chunk's merged meshes is not one of them.
        /// </summary>
        public static int Parts(in TrickParkItem item)
        {
            switch (item.Kind)
            {
                case TrickParkItemKind.Arch:
                case TrickParkItemKind.Gate:
                    return 2;
                case TrickParkItemKind.Arrows:
                case TrickParkItemKind.Kicker:
                case TrickParkItemKind.Box:
                case TrickParkItemKind.Rail:
                case TrickParkItemKind.PipeLip:
                case TrickParkItemKind.Fence:
                case TrickParkItemKind.Stump:
                case TrickParkItemKind.Bonk:
                case TrickParkItemKind.SnowCat:
                    return 1;
                case TrickParkItemKind.Wallride:
                    return BankZones(item);
                case TrickParkItemKind.Spine:
                    return 2 * BankZones(item);
                default:
                    return 0;
            }
        }

        /// <summary>A rail is solid from the side in pieces no shorter than about this (m).</summary>
        public const double SideStep = 2;

        // A rail's ridden pieces, and at most one solid piece to a step under them
        private static int RailColliders(double[] line)
        {
            int count = line.Length / 2 - 1;
            for (int i = 0; i + 3 < line.Length; i += 2) count += Math.Max(1, (int)Math.Ceiling((line[i + 2] - line[i]) / SideStep));
            return count;
        }

        /// <summary>The most colliders those pieces come to; a chunk has at most MeshColliders more.</summary>
        public static int Colliders(in TrickParkItem item)
        {
            switch (item.Kind)
            {
                case TrickParkItemKind.Box:
                case TrickParkItemKind.SnowCat:
                    // A deck and two wings to each piece; the cat's own sides stand where two of its wings would
                    return 3 * BoxPieces(item.Size);
                case TrickParkItemKind.Rail: return RailColliders(RailLines[item.Size]);
                default: return Parts(item);
            }
        }

        /// <summary>A chunk's merged meshes: its kickers, its banks, and the backs of its wallrides.</summary>
        public const int MeshColliders = 3;

        // ---- Barrels -----------------------------------------------------------------------------

        /// <summary>A padded barrel's radius and height (m).</summary>
        public const double BonkRadius = 0.45;
        public const double BonkHeight = 1.2;

        /// <summary>How near a rider's body must come to tap one: this far round it, and with the board no higher over its snow than this (m).</summary>
        public const double BonkReach = 0.85;
        public const double BonkCeiling = 1.9;

        // ---- Pads ------------------------------------------------------------------------------

        /// <summary>
        /// Every post in a rider's way wears a pad like a ship's bow, its point uphill: half as broad as
        /// PadHalf at the post, its faces at the fences' own angle off the fall line. A rider who comes
        /// straight down onto one slides off it instead of stopping dead (WallRules). PadHeight is what is
        /// drawn; its solid goes on up the post.
        /// </summary>
        public const double PadHalf = 0.75;
        public const double PadHeight = 2.6;
        public const double PadSolidHeight = 6.5;

        /// <summary>How far the pad's point stands uphill of the post, and how far it runs on past its middle (m).</summary>
        public const double PadReach = PadHalf / TrickParkLayout.FenceSlope;
        public const double PadBack = 1.5;

        /// <summary>The posts of an arch or a gate stand this far outside its clear opening (m).</summary>
        public const double PostOut = 0.5;

        /// <summary>
        /// The course places of an item's pads into x and z (room for 2 each); returns how many: both posts
        /// of the arch and of a gate, and the point where two lanes' fences meet.
        /// </summary>
        public static int Pads(in TrickParkItem item, double[] x, double[] z)
        {
            switch (item.Kind)
            {
                case TrickParkItemKind.Arch:
                case TrickParkItemKind.Gate:
                    x[0] = item.X - item.Half - PostOut;
                    x[1] = item.X + item.Half + PostOut;
                    z[0] = z[1] = item.Z;
                    return 2;

                // Its point two metres above the fences' first posts, its faces outside theirs
                case TrickParkItemKind.Arrows:
                    x[0] = item.X;
                    z[0] = item.Z - TrickParkLayout.ArrowsV + PadReach - 2;
                    return 1;

                default:
                    return 0;
            }
        }
    }
}
