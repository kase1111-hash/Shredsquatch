using System;
using System.Collections.Generic;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Terrain
{
    /// <summary>What is built or painted at a ski jump. Append only.</summary>
    public enum SkiJumpItemKind
    {
        /// <summary>The beam over the head of the in-run, with its name.</summary>
        Gate = 0,
        /// <summary>The start tower beside it.</summary>
        Tower = 1,
        /// <summary>A length of the two tracks and of the lines and twigs either side of the in-run.</summary>
        InRun = 2,
        /// <summary>A mark dyed on the snow that points into the gate.</summary>
        Funnel = 3,
        /// <summary>The table with its boards.</summary>
        Table = 4,
        /// <summary>A line across the hill, Metres from the edge.</summary>
        Line = 5,
        /// <summary>A little board beside the hill with the metres on it.</summary>
        MetreBoard = 6,
        /// <summary>A pole with a pennant on the rim.</summary>
        Flag = 7,
        /// <summary>The judges' tower.</summary>
        Judges = 8,
        /// <summary>A length of the rope before the crowd.</summary>
        Rope = 9,
        /// <summary>The board over the outrun.</summary>
        Board = 10
    }

    public struct SkiJumpItem
    {
        public SkiJumpItemKind Kind;
        public SkiJumpPlace Place;

        /// <summary>Course position of its middle (its uphill end for a length of something).</summary>
        public double X, Z;

        /// <summary>-1 or 1: the side of the jump it stands on. 0 on its line.</summary>
        public int Side;

        /// <summary>Metres down the hill, for a length of something.</summary>
        public double Length;

        /// <summary>Metres from the edge of the table, or its number in its row.</summary>
        public int Number;
    }

    /// <summary>
    /// Where everything at a ski jump stands, what of it is solid, and in what shape. What is solid hurts nobody (it goes into a
    /// SoftWall): a rider reads the board on the way to it. All in course metres, or in the space of a chunk whose middle is
    /// given; ground is the drawn snow's height in that space at a course (x, z). Engine-free.
    /// </summary>
    public static class SkiJumpSite
    {
        // ---- The in-run -------------------------------------------------------------------------

        /// <summary>The start gate: its posts from the middle, its beam over the snow (m).</summary>
        public const double GateHalf = 11.5;
        public const float GateClear = 7.4f, GateBoard = 4.4f;

        /// <summary>The start tower: from the middle, half its side, and how high its room and its roof are (m).</summary>
        public const double TowerAcross = 21.5, TowerHalf = 2.7, TowerBelowGate = 3;
        public const float TowerFloor = 15f, TowerRoom = 3.4f;

        /// <summary>The lines and twigs either side of the in-run, and the rails that take over from them above the edge (m).</summary>
        public const double RailAcross = 6.75, RailLength = 32, RailHalf = 0.32;
        public const float RailHigh = 1.0f;

        /// <summary>What is solid of a rail goes on up over it (m): nobody rides or hops over its side by mistake.</summary>
        public const float RailWall = 2.6f;
        public const double InRunPiece = 8, TrackAcross = 0.62, TrackHalf = 0.2;

        // ---- The hill ---------------------------------------------------------------------------

        /// <summary>The lines across the hill reach this far from the middle (m), and are this far apart.</summary>
        public const double LineHalf = 17;
        public const int FirstLine = 80, LastLine = 180, LineEvery = 20;

        /// <summary>The metre boards and the flags stand this far from the middle (m).</summary>
        public const double BoardAcross = 21, FlagAcross = 24.5;
        public const int FlagFrom = 44, FlagTo = 236, FlagEvery = 16;
        public const float FlagHigh = 6.5f;

        /// <summary>The judges: below the landing lanes of the ways beside the jump, on the bank (m).</summary>
        public const double JudgesFrom = 1062, JudgesAcross = 32, JudgesHalfX = 2.6, JudgesHalfZ = 5.6;
        public const float JudgesFloor = 5.2f, JudgesStorey = 3.3f;

        /// <summary>The crowd's rope and the crowd behind it, on the other side (m from the edge, and from the middle).</summary>
        public const double RopeAcross = 23.2;
        public const int RopeFrom = 144, RopeTo = 224, RopePiece = 8;
        public const int CrowdCount = 14;

        // ---- The board --------------------------------------------------------------------------

        /// <summary>The board's masts from the middle, half its face across, its face's height, and the way under it (m).</summary>
        public const double MastAcross = 17;
        public const float ScreenHalf = 14.4f, ScreenHigh = 10.08f, ScreenClear = 8.6f;

        /// <summary>A pad before a post: half its width, how far its point reaches up the hill, and how high it is solid (m).</summary>
        public const float PadHalf = 0.85f, PadReach = 2.6f, PadBack = 1.0f, PadHigh = 2.6f, PadSolid = 4.5f;

        public const int SaltCrowd = 760;
        public const int SaltCrowdLook = 761;
        public const int SaltCrowdKey = 762;

        /// <summary>
        /// Adds everything of the jumps in the course rectangle [minX, maxX) x [minZ, maxZ) to output (not cleared first). Each thing
        /// belongs whole to the rectangle its middle (a length's uphill end) stands in.
        /// </summary>
        public static void ItemsInRect(int seed, TerrainFeatureSettings s, double minX, double minZ, double maxX, double maxZ, List<SkiJumpItem> output)
        {
            if (output == null) return;
            var places = new List<SkiJumpPlace>();
            SkiJumpLayout.JumpsInRect(seed, s, minX, minZ, maxX, maxZ, places);
            if (places.Count == 0) return;

            var all = new List<SkiJumpItem>(128);
            for (int i = 0; i < places.Count; i++) Items(places[i], all);
            for (int i = 0; i < all.Count; i++)
            {
                SkiJumpItem item = all[i];
                if (item.X >= minX && item.X < maxX && item.Z >= minZ && item.Z < maxZ) output.Add(item);
            }
        }

        /// <summary>Adds everything of one jump to output.</summary>
        public static void Items(SkiJumpPlace place, List<SkiJumpItem> output)
        {
            void Add(SkiJumpItemKind kind, double across, double z, int side = 0, double length = 0, int number = 0)
            {
                output.Add(new SkiJumpItem { Kind = kind, Place = place, X = place.X + across, Z = z, Side = side, Length = length, Number = number });
            }

            int judges = place.JudgeSide, crowd = -judges;
            Add(SkiJumpItemKind.Gate, 0, place.GateZ);
            Add(SkiJumpItemKind.Tower, crowd * TowerAcross, place.GateZ + TowerBelowGate, crowd);

            int marks = (int)(SkiJumpLayout.FunnelLength / 8);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < marks; i++)
                {
                    double t = (i + 0.5) / marks;
                    Add(SkiJumpItemKind.Funnel, side * (22 - (22 - RailAcross) * t), place.GateZ - SkiJumpLayout.FunnelLength * (1 - t), side, 4.4, i);
                }
            }

            double tracks = place.TableZ - place.GateZ;
            int pieces = (int)Math.Ceiling(tracks / InRunPiece);
            for (int i = 0; i < pieces; i++) Add(SkiJumpItemKind.InRun, 0, place.GateZ + tracks * i / pieces, 0, tracks / pieces, i);
            Add(SkiJumpItemKind.Table, 0, place.TableZ);

            for (int m = FirstLine; m <= LastLine; m += LineEvery)
            {
                Add(SkiJumpItemKind.Line, 0, place.LipZ + m, 0, 0, m);
                for (int side = -1; side <= 1; side += 2) Add(SkiJumpItemKind.MetreBoard, side * BoardAcross, place.LipZ + m, side, 0, m);
            }
            for (int m = FlagFrom, n = 0; m <= FlagTo; m += FlagEvery, n++)
            {
                for (int side = -1; side <= 1; side += 2) Add(SkiJumpItemKind.Flag, side * FlagAcross, place.LipZ + m, side, 0, n);
            }
            Add(SkiJumpItemKind.Judges, judges * JudgesAcross, JudgesZ(in place), judges);
            for (int m = RopeFrom; m < RopeTo; m += RopePiece) Add(SkiJumpItemKind.Rope, crowd * RopeAcross, place.LipZ + m, crowd, RopePiece, m);
            Add(SkiJumpItemKind.Board, 0, place.BoardZ);
        }

        private static double JudgesZ(in SkiJumpPlace place) => place.OutrunEndZ - CourseMap.CliffsLength + JudgesFrom;

        /// <summary>One of the crowd (0 to CrowdCount - 1): behind the rope, or a few beside the judges, looking up at the table.</summary>
        public static PersonSpot Spectator(int seed, in SkiJumpPlace place, int index)
        {
            int key = unchecked(place.Cycle * 4096 + place.Lane * 32 + index);
            double a = TerrainFeatures.U01(seed, index, key, SaltCrowd), b = TerrainFeatures.U01(seed, index + 64, key, SaltCrowd);
            bool rope = index < CrowdCount - 4;
            int side = rope ? -place.JudgeSide : place.JudgeSide;
            double z, across;
            if (rope)
            {
                // Two and two together, a second row between the first
                double pair = (index / 2 + 0.5) / ((CrowdCount - 4) / 2);
                z = place.LipZ + RopeFrom + 4 + (RopeTo - RopeFrom - 8) * pair + (index % 2 == 0 ? -0.7 : 0.7) + 0.4 * (a - 0.5);
                across = RopeAcross + 1.5 + (index / 2 % 2) * 1.8 + 0.8 * b;
            }
            else
            {
                z = place.LipZ + 178 + 7 * (index - CrowdCount + 4) + 2 * a;
                across = BoardAcross + 6 + 2 * b;
            }
            double x = place.X + side * across;
            double toX = place.X - x, toZ = place.LipZ + 95 - z;
            bool child = index % 5 == 3;
            int look = PersonLooks.Pick(child ? PersonCast.Kid : PersonCast.Town, TerrainFeatures.U01(seed, index, key, SaltCrowdLook));
            return new PersonSpot
            {
                X = x, Z = z, Yaw = (float)(Math.Atan2(toX, toZ) * 180 / Math.PI), Activity = PersonActivity.Stand, WalkToX = x, WalkToZ = z, Look = look,
                Cast = PersonLooks.Get(look).Cast, SkiJump = true, Key = (int)(TerrainFeatures.Hash(seed, index, key, SaltCrowdKey) >> 1),
                RoomLeft = side < 0 ? 1.8f : 0.8f, RoomRight = side < 0 ? 0.8f : 1.8f
            };
        }

        // ---- What is solid ------------------------------------------------------------------------

        /// <summary>True on the table and within room of anything solid (a course place).</summary>
        public static bool Blocks(in SkiJumpPlace p, double x, double z, double room)
        {
            double u = Math.Abs(x - p.X), side = x < p.X ? -1 : 1;
            if (z > p.TableZ - room && z < p.LipZ + room) return u < RailAcross + RailHalf + room;
            if (z > p.LipZ - RailLength - PadReach - room && z <= p.TableZ) return Math.Abs(u - RailAcross) < RailHalf + room;
            if (Post(u - (GateHalf), z - p.GateZ, room)) return true;
            if (side != p.JudgeSide && InBow(u - TowerAcross, z - p.GateZ - TowerBelowGate, TowerHalf, TowerHalf, 4, room)) return true;
            if (side == p.JudgeSide && InBow(u - JudgesAcross, z - JudgesZ(in p), JudgesHalfX, JudgesHalfZ, 4, room)) return true;
            return Post(u - MastAcross, z - p.BoardZ, room);
        }

        private static bool Post(double dx, double dz, double room) => Math.Abs(dx) < PadHalf + room && dz > -PadReach - room && dz < PadBack + room;

        private static bool InBow(double dx, double dz, double halfX, double halfZ, double reach, double room)
        {
            return Math.Abs(dx) < halfX + room && dz > -halfZ - reach - room && dz < halfZ + room;
        }

        /// <summary>
        /// Adds what is solid of an item to triangles (three points each, facing outward) in the chunk's space: pads, towers and rails.
        /// </summary>
        public static void Solid(in SkiJumpItem item, double originX, double originZ, Func<double, double, float> ground, List<Vec3> triangles)
        {
            switch (item.Kind)
            {
                case SkiJumpItemKind.Gate:
                case SkiJumpItemKind.Board:
                    double half = item.Kind == SkiJumpItemKind.Gate ? GateHalf : MastAcross;
                    for (int side = -1; side <= 1; side += 2) Bow(item.X + side * half, item.Z, PadHalf, PadBack, PadReach, PadSolid);
                    break;
                case SkiJumpItemKind.Tower: Bow(item.X, item.Z, (float)TowerHalf, (float)TowerHalf, 4f, 6f); break;
                case SkiJumpItemKind.Judges: Bow(item.X, item.Z, (float)JudgesHalfX, (float)JudgesHalfZ, 4f, JudgesFloor + 4f); break;
                case SkiJumpItemKind.Table:
                    for (int side = -1; side <= 1; side += 2) Rail(item.Place, side);
                    break;
            }

            // An upright solid with a point up the hill: whoever comes down on it is led past
            void Bow(double x, double z, float halfX, float halfZ, float reach, float high)
            {
                float y = ground(x, z), px = (float)(x - originX), pz = (float)(z - originZ), up = ground(x, z - halfZ - reach) - y;
                var plan = new[] { new Vec3(px, 0f, pz - halfZ - reach), new Vec3(px + halfX, 0f, pz - halfZ), new Vec3(px + halfX, 0f, pz + halfZ),
                    new Vec3(px - halfX, 0f, pz + halfZ), new Vec3(px - halfX, 0f, pz - halfZ) };
                var middle = new Vec3(px, 0f, pz);
                float low = y - 2.5f, top = y + high + Math.Max(0f, up);
                for (int i = 0; i < plan.Length; i++)
                {
                    Vec3 a = plan[i], b = plan[(i + 1) % plan.Length];
                    Vec3 outward = (a + b) * 0.5f - middle;
                    Quad(triangles, With(a, low), With(b, low), With(b, top), With(a, top), outward);
                    Triangle(triangles, With(a, top), With(b, top), With(middle, top + 0.6f), new Vec3(0f, 1f, 0f));
                }
            }

            // A rail beside the last of the in-run and the table: upright, for on a side that leans a rider hangs while the hill falls away under
            // them, and is over it. A narrow roof on top, so that nobody stands on it, and a point at its head
            void Rail(SkiJumpPlace place, int side)
            {
                Vec3[][] cuts = RailCuts(in place, side, originX, originZ, ground);
                for (int i = 0; i + 1 < cuts.Length; i++)
                {
                    Vec3[] a = cuts[i], b = cuts[i + 1];
                    for (int out_ = -1; out_ <= 1; out_ += 2)
                    {
                        Quad(triangles, Foot(a, out_), Foot(b, out_), Top(b, out_), Top(a, out_), new Vec3(out_, 0f, 0f));
                        Quad(triangles, Top(a, out_), Top(b, out_), Ridge(b), Ridge(a), new Vec3(out_, 0.5f, 0f));
                    }
                }
                Vec3[] end = cuts[cuts.Length - 1];
                Quad(triangles, Foot(end, -1), Foot(end, 1), Top(end, 1), Top(end, -1), new Vec3(0f, 0f, 1f));
                Triangle(triangles, Top(end, -1), Top(end, 1), Ridge(end), new Vec3(0f, 0f, 1f));

                Vec3 Foot(Vec3[] cut, int out_) => cut[1 + out_];
                Vec3 Top(Vec3[] cut, int out_) => new Vec3(cut[1 + out_].X, cut[1].Y + RailWall - 0.4f, cut[1].Z);
                Vec3 Ridge(Vec3[] cut) => new Vec3(cut[1].X, cut[1].Y + RailWall, cut[1].Z);
            }
        }

        /// <summary>A rail's cross cuts down the hill: its foot toward -x, its ridge, its foot toward +x. The first is a point on the snow.</summary>
        public static Vec3[][] RailCuts(in SkiJumpPlace place, int side, double originX, double originZ, Func<double, double, float> ground)
        {
            const int Pieces = 8;
            Vec3[][] deck = Deck(in place, originX, originZ, ground);
            double x = place.X + side * RailAcross, head = place.LipZ - RailLength, foot = place.LipZ - 0.4;
            var cuts = new Vec3[Pieces + 2][];
            for (int i = 0; i < cuts.Length; i++)
            {
                double z = i == 0 ? head - 1.8 : head + (foot - head) * (i - 1) / Pieces;
                float snow = ground(x, z), over = snow, px = (float)(x - originX), pz = (float)(z - originZ);
                if (z > place.TableZ) over = Math.Max(snow, DeckHeight(deck, pz, side < 0 ? 0 : DeckAcross));
                float half = i == 0 ? 0.02f : (float)RailHalf, high = i == 0 ? 0.05f : RailHigh;
                // The feet a little nearer to each other the higher the table stands: the side stays steep
                cuts[i] = new[] { new Vec3(px - half, snow - 0.8f, pz), new Vec3(px, over + high, pz), new Vec3(px + half, snow - 0.8f, pz) };
            }
            return cuts;
        }

        // ---- The table ------------------------------------------------------------------------------

        /// <summary>The table's pieces across, and its cuts down the hill.</summary>
        public const int DeckAcross = 4;
        private static readonly double[] DeckAt = { -0.9, 0, 1.5, 3, 4.5, 6, SkiJumpLayout.TableLength - SkiJumpLayout.TableStraight, SkiJumpLayout.TableLength };

        /// <summary>
        /// The top of the table in the chunk's space: a row of points across it, from -x to +x, at each cut down the hill. It leaves the snow as
        /// steep as the snow is there, grows level and ends straight, three metres and more over the edge.
        /// </summary>
        public static Vec3[][] Deck(in SkiJumpPlace place, double originX, double originZ, Func<double, double, float> ground)
        {
            const double Curve = SkiJumpLayout.TableLength - SkiJumpLayout.TableStraight;
            double lean = Math.Max(0.3, (ground(place.X, place.TableZ - 2) - ground(place.X, place.TableZ + 4)) / 6.0);
            float middle = ground(place.X, place.TableZ);
            var cuts = new Vec3[DeckAt.Length][];
            for (int k = 0; k < cuts.Length; k++)
            {
                double at = DeckAt[k], z = place.TableZ + at, along = Math.Min(Math.Max(at, 0), Curve);
                double fall = lean * along - (lean - SkiJumpLayout.TableGrade) * along * along / (2 * Curve) + SkiJumpLayout.TableGrade * Math.Max(0, at - Curve);
                double level = TerrainFeatures.Smooth(0, Curve, at);
                cuts[k] = new Vec3[DeckAcross + 1];
                for (int i = 0; i <= DeckAcross; i++)
                {
                    double x = place.X - SkiJumpLayout.TableHalf + 2 * SkiJumpLayout.TableHalf * i / DeckAcross;
                    float y = k == 0 ? ground(x, z) - 0.05f : (float)(ground(x, place.TableZ) * (1 - level) + middle * level - fall) + 0.05f;
                    cuts[k][i] = new Vec3((float)(x - originX), y, (float)(z - originZ));
                }
            }
            return cuts;
        }

        /// <summary>The height of a table (Deck) at a z of its own space, on one of its lines from end to end.</summary>
        public static float DeckHeight(Vec3[][] deck, float z, int line)
        {
            int k = 0;
            while (k + 2 < deck.Length && z > deck[k + 1][line].Z) k++;
            Vec3 a = deck[k][line], b = deck[k + 1][line];
            float t = Math.Min(1f, Math.Max(0f, (z - a.Z) / (b.Z - a.Z)));
            return a.Y + (b.Y - a.Y) * t;
        }

        /// <summary>The fall of the table's straight end as an angle (degrees).</summary>
        public static readonly float DeckAngle = (float)(Math.Atan(SkiJumpLayout.TableGrade) * 180 / Math.PI);

        /// <summary>Adds what is ridden of the table to triangles.</summary>
        public static void DeckSolid(Vec3[][] deck, List<Vec3> triangles)
        {
            var up = new Vec3(0f, 1f, 0f);
            for (int k = 0; k + 1 < deck.Length; k++)
            {
                for (int i = 0; i < DeckAcross; i++) Quad(triangles, deck[k][i], deck[k][i + 1], deck[k + 1][i + 1], deck[k + 1][i], up);
            }
        }

        // ---- Triangles --------------------------------------------------------------------------------

        private static Vec3 With(Vec3 v, float y) => new Vec3(v.X, y, v.Z);

        private static void Triangle(List<Vec3> into, Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            bool turned = Vec3.Dot(Vec3.Cross(b - a, c - a), outward) < 0f;
            into.Add(a);
            into.Add(turned ? c : b);
            into.Add(turned ? b : c);
        }

        private static void Quad(List<Vec3> into, Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            Triangle(into, a, b, c, outward);
            Triangle(into, a, c, d, outward);
        }
    }
}
