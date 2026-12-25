using System;
using System.Collections.Generic;

namespace Shredsquatch.Terrain
{
    /// <summary>What a box of the Alpine Lodge is to a rider.</summary>
    public enum LodgeBoxRole
    {
        /// <summary>Something to brush along or hit (tag Rock, Obstacles layer, LodgeWall).</summary>
        Wall,
        /// <summary>A roof, a ramp, a pad or a kicker: ridden like snow (Ground layer, SignedDeck).</summary>
        Deck
    }

    /// <summary>
    /// One box collider of a lodge, in its own frame (x from the lane's centre, y from the section's first row,
    /// v into the section). Pitch is how far its nose points down (degrees), Yaw how far it is turned from the
    /// fall line; the box is turned about its centre, yaw then pitch.
    /// </summary>
    public struct LodgeBox
    {
        public LodgeBoxRole Role;
        /// <summary>The solid it was cut from; meaningless when Fence is set.</summary>
        public LodgeSolidKind Kind;
        public bool Fence;
        public double X, Y, V, Width, Height, Length, Pitch, Yaw;

        /// <summary>Level and square to the hill, so it can share one object with others.</summary>
        public bool Square => Pitch == 0 && Yaw == 0;
    }

    /// <summary>
    /// The solids of a LodgePlan as box colliders. Boxes and not a mesh, for a box is solid all through: a rider
    /// put down after a fall is never found a place inside a room.
    /// - What has a level top is one level box from under the snow.
    /// - A roof, a ramp, a pad and a kicker is a thin pitched deck whose top is exactly the plan's, with level
    ///   boxes under it cut short enough to stay below it.
    /// - Low furniture that follows the floor, a canopy and a length of fence is one pitched box.
    /// Engine-free, so the tests can count them and stand on them.
    /// </summary>
    public static class LodgeBoxes
    {
        /// <summary>
        /// A deck's thickness, and how much narrower than its walls it is on each side (m). Thick enough to
        /// close the side down to the level boxes under it.
        /// </summary>
        public const double DeckThickness = 1.25, DeckInset = 0.05;
        /// <summary>
        /// The walls under a deck stay this far below its top (m): out of the ball RiderRelocation.Reach round a
        /// point ProbeHeight over the deck, so a deck is a clear place to stand after a fall.
        /// </summary>
        public const double UnderDeck = 0.65;
        /// <summary>How far a box reaches into the snow (m).</summary>
        public const double Footing = 0.6;
        /// <summary>The longest slice of a wall whose top falls (m), and the most its top may fall in one: more under a deck, whose own side hides the difference.</summary>
        public const double Slice = 12, SliceDrop = 0.6, DeckSliceDrop = 1.2;

        /// <summary>The boxes whose middle stands in [v0, v1), added to output.</summary>
        public static void InRange(LodgePlan plan, double v0, double v1, List<LodgeBox> output)
        {
            if (plan == null || output == null) return;
            foreach (LodgeSolid s in plan.Solids) Solid(s, v0, v1, output);
            foreach (LodgeFence f in plan.Fences) Fence(f, v0, v1, output);
        }

        private const double EasingCut = 20;

        private static double F(double v) => LodgeFloor.Height(v);

        private static void Solid(in LodgeSolid s, double v0, double v1, List<LodgeBox> output)
        {
            if (s.Overhead)
            {
                if (In(s.MidV, v0, v1)) output.Add(Pitched(s, LodgeBoxRole.Wall, s.X0, s.X1, s.Top0, s.Top1, s.Top0 - s.Under0));
                return;
            }

            if (s.Ride)
            {
                if (In(s.MidV, v0, v1)) output.Add(Pitched(s, LodgeBoxRole.Deck, s.X0 + DeckInset, s.X1 - DeckInset, s.Top0, s.Top1, DeckThickness));
                Slices(s, UnderDeck, DeckSliceDrop, v0, v1, output);
                return;
            }

            if (s.Top0 == s.Top1)
            {
                if (In(s.MidV, v0, v1)) output.Add(Level(s, s.V0, s.V1, s.Top0));
                return;
            }

            if (Low(s.Kind))
            {
                if (In(s.MidV, v0, v1)) output.Add(Pitched(s, LodgeBoxRole.Wall, s.X0, s.X1, s.Top0, s.Top1, s.TopAt(s.MidV) - F(s.MidV) + Footing));
                return;
            }

            Slices(s, 0, SliceDrop, v0, v1, output);
        }

        private static bool Low(LodgeSolidKind kind)
        {
            return kind == LodgeSolidKind.Ledge || kind == LodgeSolidKind.Planter || kind == LodgeSolidKind.Bench
                || kind == LodgeSolidKind.Porch || kind == LodgeSolidKind.FrontDesk || kind == LodgeSolidKind.GameTable;
        }

        private static bool In(double v, double v0, double v1) => v >= v0 && v < v1;

        // Level boxes under a top that falls (or climbs), each as high as the lower end of its slice
        private static void Slices(in LodgeSolid s, double under, double most, double v0, double v1, List<LodgeBox> output)
        {
            double length = s.V1 - s.V0, drop = Math.Abs(s.Top1 - s.Top0);
            int count = Math.Max(1, Math.Max((int)Math.Ceiling(length / Slice), (int)Math.Ceiling(drop / most)));
            for (int i = 0; i < count; i++)
            {
                double a = s.V0 + length * i / count, b = s.V0 + length * (i + 1) / count;
                if (!In((a + b) * 0.5, v0, v1)) continue;
                double top = Math.Min(s.TopAt(a), s.TopAt(b)) - under;
                if (top < Math.Max(F(a), F(b)) + 0.1) continue;      // nothing of it stands over the snow
                output.Add(Level(s, a, b, top));
            }
        }

        private static LodgeBox Level(in LodgeSolid s, double a, double b, double top)
        {
            double foot = Math.Min(F(a), F(b)) - Footing;
            return new LodgeBox
            {
                Role = LodgeBoxRole.Wall, Kind = s.Kind, X = s.MidX, Y = (foot + top) * 0.5, V = (a + b) * 0.5,
                Width = s.X1 - s.X0, Height = top - foot, Length = b - a
            };
        }

        // A box whose top runs exactly from top0 at the solid's V0 to top1 at its V1
        private static LodgeBox Pitched(in LodgeSolid s, LodgeBoxRole role, double x0, double x1, double top0, double top1, double thickness)
        {
            double run = s.V1 - s.V0, slope = Math.Atan2(top0 - top1, run);
            // From the middle of the top face, square down through it
            return new LodgeBox
            {
                Role = role, Kind = s.Kind,
                X = (x0 + x1) * 0.5, Y = (top0 + top1) * 0.5 - Math.Cos(slope) * thickness * 0.5, V = s.MidV - Math.Sin(slope) * thickness * 0.5,
                Width = x1 - x0, Height = thickness, Length = run / Math.Cos(slope), Pitch = slope * 180 / Math.PI
            };
        }

        // A straight wall along the falling floor: a box between each two rows where the floor turns. Above the doors
        // the slope eases all the way down, so there it is cut every few rows
        private static void Fence(in LodgeFence f, double v0, double v1, List<LodgeBox> output)
        {
            double at = f.Av;
            while (at < f.Bv - 1e-6)
            {
                double to = PieceEnd(f, at);
                if (In((at + to) * 0.5, v0, v1)) output.Add(FencePiece(f, at, to));
                at = to;
            }
        }

        private static double PieceEnd(in LodgeFence f, double at)
        {
            double to = f.Bv;
            foreach (LodgeFloor.Bank bank in LodgeFloor.Banks)
            {
                if (bank.V0 > at + 1e-6 && bank.V0 < to) to = bank.V0;
                if (bank.V1 > at + 1e-6 && bank.V1 < to) to = bank.V1;
            }
            return at < LodgeFloor.From ? Math.Min(to, Math.Min(LodgeFloor.From, at + EasingCut)) : to;
        }

        private static LodgeBox FencePiece(in LodgeFence f, double a, double b)
        {
            double xa = f.Ax + (f.Bx - f.Ax) * (a - f.Av) / (f.Bv - f.Av), xb = f.Ax + (f.Bx - f.Ax) * (b - f.Av) / (f.Bv - f.Av);
            double run = Math.Sqrt((xb - xa) * (xb - xa) + (b - a) * (b - a)), drop = F(a) - F(b);
            double slope = Math.Atan2(drop, run), yaw = Math.Atan2(xb - xa, b - a), height = f.Height + Footing;
            double back = Math.Sin(slope) * height * 0.5;

            // The ends of a tilted box lean back up the hill, a steep one's more than the flatter one's below it:
            // it runs on far enough to close the gap that leaves at its foot
            double length = run / Math.Cos(slope);
            if (b < f.Bv - 1e-6)
            {
                double c = PieceEnd(f, b), next = Math.Atan2(F(b) - F(c), (c - b) * run / (b - a));
                double gap = (Math.Sin(slope) - Math.Sin(next)) * height;
                if (gap > 0) length += gap / Math.Cos(slope);
            }
            double further = (length - run / Math.Cos(slope)) * 0.5, flat = further * Math.Cos(slope) - back;
            return new LodgeBox
            {
                Role = LodgeBoxRole.Wall, Fence = true,
                X = (xa + xb) * 0.5 + Math.Sin(yaw) * flat,
                Y = (F(a) + F(b)) * 0.5 + f.Height - Math.Cos(slope) * height * 0.5 - Math.Sin(slope) * further,
                V = (a + b) * 0.5 + Math.Cos(yaw) * flat,
                Width = f.Thickness, Height = height, Length = length, Pitch = slope * 180 / Math.PI, Yaw = yaw * 180 / Math.PI
            };
        }
    }
}
