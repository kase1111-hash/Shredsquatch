using System;
using System.Collections.Generic;
using Shredsquatch.Terrain;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A mine shaft's models (MineShaft), one part of it at a time. Outer is what is seen from the slope: the snow of the hillock, the
    /// log walls of the cuttings, the portals with their lanterns and the board that says what it is, and a dark lining that keeps the
    /// tunnel shut when nobody is near enough for its inside to be drawn. Inner is that inside: timber frames, planks with
    /// rock behind them, lanterns with the light they throw, crystals, side pockets with an ore cart in them, and the sleepers under the rails.
    /// Nothing of it stands further in than its solid walls and roof do. Engine-free.
    /// </summary>
    public static class MineShaftArt
    {
        /// <summary>What the board over the way in says.</summary>
        public const string Words = "MINE";

        /// <summary>The most triangles one part's outside and inside have.</summary>
        public const int MostOuter = 3000, MostInner = 5000;

        /// <summary>The part names' beginning, but for the snow's (GroundScatter.SnowPart).</summary>
        public const string Prefix = "Mine";

        // Frames stand this far apart, sleepers lie this far apart, and every third frame has a lantern (m)
        private const float Frame = 4f, Sleeper = 2f, SleeperLight = 4f;
        private const int LanternEvery = 3;

        private const float Wall = (float)MineShaftShape.HalfInside, Room = (float)MineShaftShape.Headroom;

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1.00f);
        private static readonly ArtColor Timber = new ArtColor(0.40f, 0.27f, 0.17f);
        private static readonly ArtColor Plank = new ArtColor(0.52f, 0.36f, 0.22f);
        private static readonly ArtColor LitWood = new ArtColor(0.72f, 0.48f, 0.26f);
        private static readonly ArtColor Rock = new ArtColor(0.27f, 0.25f, 0.27f);
        private static readonly ArtColor LitRock = new ArtColor(0.50f, 0.38f, 0.28f);
        private static readonly ArtColor Dark = new ArtColor(0.05f, 0.04f, 0.04f);
        private static readonly ArtColor Iron = new ArtColor(0.17f, 0.17f, 0.19f);
        private static readonly ArtColor Lamp = new ArtColor(1.00f, 0.78f, 0.36f);
        private static readonly ArtColor Teal = new ArtColor(0.22f, 0.86f, 0.86f);
        private static readonly ArtColor Violet = new ArtColor(0.62f, 0.36f, 0.95f);
        private static readonly ArtColor White = new ArtColor(0.96f, 0.93f, 0.84f);

        /// <summary>Everything one of these needs while it draws.</summary>
        private sealed class Pen
        {
            public MineShaft Shaft;
            public ModelBuilder B;
            public bool Light;
            public int Seed;

            public Vec3 At(double u, double y, double v) => Shaft.At(u, y, v);

            // The same 0 to 1 for a thing of the shaft every time, whichever part is asked for
            public float Roll(int a, int b) => (float)TerrainFeatures.U01(Seed, a, b, MineShaftShape.SaltMineShaft);

            public void Wood() => B.Paint("MineTimber", Timber, new ArtColor(0.055f, 0.034f, 0.018f)).Texture(ArtTexture.Wood);
            public void Boards() => B.Paint("MinePlank", Plank, new ArtColor(0.050f, 0.030f, 0.015f)).Texture(ArtTexture.Wood);
            public void Lit() => B.Paint("MineLitWood", LitWood, new ArtColor(0.33f, 0.18f, 0.06f)).Texture(ArtTexture.Wood);
            public void Stone() => B.Paint("MineRock", Rock).Texture(ArtTexture.Rock);
            public void LitStone() => B.Paint("MineLitRock", LitRock, new ArtColor(0.22f, 0.12f, 0.05f)).Texture(ArtTexture.Rock);
            public void Black() => B.Paint("MineDark", Dark);
            public void Metal() => B.Paint("MineIron", Iron, 0.4f, 0.3f);
            public void Glow() => B.Paint("MineLamp", Lamp, Lamp.Scaled(0.95f));

            public void Flat(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
            {
                B.Triangle(a, b, c, outward);
                B.Triangle(a, c, d, outward);
            }

            /// <summary>A squared beam from p to q, wide across and high up.</summary>
            public void Beam(Vec3 p, Vec3 q, float wide, float high)
            {
                Vec3 d = q - p, m = (p + q) * 0.5f;
                float flat = (float)Math.Sqrt(d.X * d.X + d.Z * d.Z);
                B.Push().Translate(m.X, m.Y, m.Z);
                if (flat > 1e-4f) B.RotateY((float)(Math.Atan2(d.X, d.Z) * 180 / Math.PI));
                B.RotateX((float)(Math.Atan2(-d.Y, flat) * 180 / Math.PI)).Box(wide, high, d.Length).Pop();
            }
        }

        private static Pen Take(MineShaft shaft, string name, bool light)
        {
            return new Pen { Shaft = shaft, B = new ModelBuilder(name), Light = light, Seed = shaft.Ride.Id };
        }

        #region Outside

        /// <summary>One part's outside.</summary>
        public static ArtModel Outer(MineShaft shaft, int part, bool light)
        {
            Pen pen = Take(shaft, "MineOuter" + part, light);
            MineShaft.PartOf(part, out MineShaftPart kind, out double from, out double to);

            var skin = new List<Vec3>();
            shaft.AddMound(part, skin);
            pen.B.Paint(GroundScatter.SnowPart, Snow);
            for (int i = 0; i < skin.Count; i += 3) pen.B.Triangle(skin[i], skin[i + 1], skin[i + 2], Vec3.Up);

            if (kind == MineShaftPart.Tunnel)
            {
                for (double v = from; v < to - 1e-6; v += Frame) Lining(pen, v);
                if (part == 1) Headframe(pen);
            }
            else
            {
                Cribs(pen, from, to);
                Portal(pen, kind == MineShaftPart.Entry);
            }
            ArtModel model = pen.B.Build();
            Round(shaft, model);
            return model;
        }

        // The snow is shaded as the round hill it is, the same on either side of where two parts of it meet
        private static void Round(MineShaft shaft, ArtModel model)
        {
            const double step = 0.6;
            Vec3 middle = shaft.At(0, 0, 0);
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name != GroundScatter.SnowPart) continue;
                for (int i = 0; i < part.Vertices.Count; i++)
                {
                    double u = part.Vertices[i].X - middle.X, v = part.Vertices[i].Z - middle.Z;
                    double across = shaft.Mound(u + step, v) - shaft.Mound(u - step, v), along = shaft.Mound(u, v + step) - shaft.Mound(u, v - step);
                    part.Normals[i] = new Vec3((float)-across, (float)(2 * step), (float)-along).Normalized();
                }
            }
        }

        // The dark behind everything, a bay of it: open where a side pocket is
        private static void Lining(Pen pen, double v)
        {
            const double wide = Wall + 0.75, high = 0.62;
            double w = v + Frame, a = pen.Shaft.Roof(v) + high, b = pen.Shaft.Roof(w) + high;
            pen.Black();
            pen.Flat(pen.At(-wide, a, v), pen.At(wide, a, v), pen.At(wide, b, w), pen.At(-wide, b, w), new Vec3(0f, -1f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                if (HasPocket(pen, side, v)) continue;
                pen.Flat(pen.At(side * wide, a, v), pen.At(side * wide, b, w), pen.At(side * wide, b - Room - 2, w), pen.At(side * wide, a - Room - 2, v), new Vec3(-side, 0f, 0f));
            }
        }

        // The cuttings' walls: heavy boards one over another between posts, and a log along the top that holds the snow back
        private static void Cribs(Pen pen, double from, double to)
        {
            const float board = 0.52f;
            for (int side = -1; side <= 1; side += 2)
            {
                var into = new Vec3(-side, 0f, 0f);
                for (double v = from; v < to - 1e-6; v += Frame)
                {
                    double w = v + Frame, ua = side * MineShaftShape.Inner(v), ub = side * MineShaftShape.Inner(w);
                    double lowA = pen.Shaft.Snow(ua, v) - 0.3, lowB = pen.Shaft.Snow(ub, w) - 0.3, topA = pen.Shaft.Top(side, v) + 0.06, topB = pen.Shaft.Top(side, w) + 0.06;
                    if (Math.Max(topA - lowA, topB - lowB) < 0.75) continue;

                    pen.Boards();
                    int rows = (int)Math.Ceiling(Math.Max(topA - lowA, topB - lowB) / board);
                    for (int r = 0; r < rows; r++)
                    {
                        // Each board stands a little proud of the next, with a dark line of shade under it
                        double back = pen.Light || (r & 1) == 0 ? 0.02 : 0.09;
                        double a0 = Math.Min(topA, lowA + r * board), a1 = Math.Min(topA, a0 + board), b0 = Math.Min(topB, lowB + r * board), b1 = Math.Min(topB, b0 + board);
                        Vec3 p = pen.At(ua + side * back, a0, v), q = pen.At(ub + side * back, b0, w), s = pen.At(ub + side * back, b1, w), t = pen.At(ua + side * back, a1, v);
                        pen.Flat(p, q, s, t, into);
                        if (back < 0.05 && !pen.Light)
                        {
                            pen.Flat(t, s, s + new Vec3(side * 0.08f, 0f, 0f), t + new Vec3(side * 0.08f, 0f, 0f), Vec3.Up);
                            pen.Flat(p, q, q + new Vec3(side * 0.08f, 0f, 0f), p + new Vec3(side * 0.08f, 0f, 0f), new Vec3(0f, -1f, 0f));
                        }
                    }

                    pen.Wood();
                    bool portal = v == MineShaftShape.Exit;
                    if (!portal) pen.Beam(pen.At(ua + side * 0.02, lowA - 0.3, v), pen.At(ua + side * 0.02, topA + 0.12, v), 0.3f, 0.3f);
                    pen.B.Paint("MineLog", Timber).Texture(ArtTexture.Bark);
                    pen.B.Tube(pen.At(ua + side * 0.16, topA + 0.02, v), pen.At(ub + side * 0.16, topB + 0.02, w), 0.17f, 0.17f, pen.Light ? 5 : 7);
                }
            }
        }

        // The portal: two great posts and two beams over them that stick out either side, planks up to the snow on top, a
        // lantern on each post, and over the way in the board
        private static void Portal(Pen pen, bool entry)
        {
            double v = entry ? MineShaftShape.Portal : MineShaftShape.Exit, face = entry ? -1 : 1;
            double roof = pen.Shaft.Roof(v), top = Math.Min(pen.Shaft.Mound(0, v), Math.Min(pen.Shaft.Mound(-Wall, v), pen.Shaft.Mound(Wall, v)));
            Vec3 toward = new Vec3(0f, 0f, (float)face);

            // Solid from the roof to the snow, on the face of the hillock and a hand's breadth out
            pen.Boards();
            double wide = Wall + MineShaftShape.WallThick, out_ = v + face * 0.03;
            for (int side = -1; side <= 1; side += 2)
            {
                pen.Flat(pen.At(0, roof - 0.05, out_), pen.At(side * wide, roof - 0.05, out_), pen.At(side * wide, pen.Shaft.Mound(side * wide, v), out_), pen.At(0, pen.Shaft.Mound(0, v), out_), toward);
            }

            pen.Wood();
            for (int side = -1; side <= 1; side += 2)
            {
                double u = side * (Wall + 0.28);
                pen.Beam(pen.At(u, pen.Shaft.Snow(u, v) - 0.8, v + face * 0.14), pen.At(u, roof + 0.05, v + face * 0.14), 0.52f, 0.52f);

                // A knee under the beam
                pen.Beam(pen.At(side * (Wall + 0.05), roof - 0.95, v + face * 0.2), pen.At(side * (Wall - 0.95), roof + 0.02, v + face * 0.2), 0.22f, 0.22f);
            }
            pen.Beam(pen.At(-wide - 0.85, roof + 0.26, v + face * 0.18), pen.At(wide + 0.85, roof + 0.26, v + face * 0.18), 0.6f, 0.5f);
            pen.Beam(pen.At(-wide - 0.35, top - 0.02, v + face * 0.12), pen.At(wide + 0.35, top - 0.02, v + face * 0.12), 0.42f, 0.34f);

            // Snow lying on the beams' ends and along the upper one
            pen.B.Paint("MineSnow", Snow);
            pen.Beam(pen.At(-wide - 0.3, top + 0.19, v + face * 0.13), pen.At(wide + 0.3, top + 0.19, v + face * 0.13), 0.5f, 0.1f);

            // Iron straps round the great beam
            pen.Metal();
            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 at = pen.At(side * (Wall + 0.28), roof + 0.26, v + face * 0.18);
                pen.B.Push().Translate(at.X, at.Y, at.Z).Box(0.16f, 0.56f, 0.66f).Pop();
            }

            for (int side = -1; side <= 1; side += 2)
            {
                Vec3 at = pen.At(side * (Wall + 0.28), roof - 0.75, v + face * 0.62);
                Lantern(pen, at, new Vec3(0f, 0f, (float)-face), 1.5f);
            }

            if (entry) Board(pen, pen.At(0, 0.5 * (roof + 0.5 + top) + 0.02, v + face * 0.42));
            Cart(pen, entry);
        }

        // The winding tower (MineShaftShape.TowerAt)
        private static void Headframe(Pen pen)
        {
            const double TowerAt = MineShaftShape.TowerAt;
            const float leg = (float)MineShaftShape.TowerLeg;
            double crest = pen.Shaft.Mound(0, TowerAt), top = crest + MineShaftShape.TowerHeight, low = crest + MineShaftShape.TowerRoom + 0.2;
            pen.Wood();
            for (int side = -1; side <= 1; side += 2)
            {
                pen.Shaft.TowerLeg(side, -1, out Vec3 a, out Vec3 b);
                pen.Shaft.TowerLeg(side, 1, out Vec3 c, out Vec3 d);
                pen.Beam(a, b, leg, leg);
                pen.Beam(c, d, leg, leg);
                float s = 0.52f, t = 0.86f;
                pen.Beam(a + (b - a) * s, c + (d - c) * s, 0.2f, 0.24f);
                if (!pen.Light) pen.Beam(a + (b - a) * s, c + (d - c) * t, 0.14f, 0.18f);
            }

            // Two beams across, a cross of braces between them, and a cap with snow on it
            double w = MineShaftShape.TowerAcross - 0.45;
            pen.Beam(pen.At(-w - 0.3, low, TowerAt - 0.95), pen.At(w + 0.3, low, TowerAt - 0.95), 0.28f, 0.36f);
            pen.Beam(pen.At(-w - 0.1, top, TowerAt), pen.At(w + 0.1, top, TowerAt), 0.95f, 0.34f);
            pen.Beam(pen.At(-w + 0.1, low + 0.2, TowerAt - 0.8), pen.At(-0.9, top - 0.2, TowerAt - 0.42), 0.16f, 0.2f);
            pen.Beam(pen.At(w - 0.1, low + 0.2, TowerAt - 0.8), pen.At(0.9, top - 0.2, TowerAt - 0.42), 0.16f, 0.2f);
            pen.B.Paint("MineSnow", Snow);
            pen.Beam(pen.At(-w, top + 0.22, TowerAt), pen.At(w, top + 0.22, TowerAt), 0.85f, 0.1f);

            // The wheel, and the rope that runs over it and down into the hill behind
            pen.Metal();
            const float radius = 1.35f;
            const int rim = 12;
            double hub = top + radius + 0.55;
            for (int i = 0; i < rim; i++)
            {
                double a = 2 * Math.PI * i / rim, b = 2 * Math.PI * (i + 1) / rim;
                pen.Beam(pen.At(radius * Math.Sin(a), hub + radius * Math.Cos(a), TowerAt), pen.At(radius * Math.Sin(b), hub + radius * Math.Cos(b), TowerAt), 0.16f, 0.16f);
                if (i % (pen.Light ? 4 : 2) == 0) pen.Beam(pen.At(0, hub, TowerAt), pen.At(radius * Math.Sin(a), hub + radius * Math.Cos(a), TowerAt), 0.08f, 0.08f);
            }
            pen.B.Tube(pen.At(0, hub, TowerAt - 0.35), pen.At(0, hub, TowerAt + 0.35), 0.2f, 0.2f, 6);
            pen.Wood();
            for (int end = -1; end <= 1; end += 2)
            {
                pen.Beam(pen.At(-0.75, top + 0.1, TowerAt + end * 0.3), pen.At(0, hub + 0.12, TowerAt + end * 0.3), 0.14f, 0.16f);
                pen.Beam(pen.At(0.75, top + 0.1, TowerAt + end * 0.3), pen.At(0, hub + 0.12, TowerAt + end * 0.3), 0.14f, 0.16f);
            }

            for (int side = -1; side <= 1; side += 2) Lantern(pen, pen.At(side * (w - 0.6), low - 0.62, TowerAt - 0.95), new Vec3(0f, 0f, 0f), 1.5f);
        }

        private static void Board(Pen pen, Vec3 at)
        {
            const float cell = 0.16f;
            float width = PropArt.TextWidth(Words, cell) + 0.6f, height = 5 * cell + 0.36f;
            pen.Boards();
            pen.B.Push().Translate(at.X, at.Y, at.Z).RotateZ(-2.5f).Box(width, height, 0.1f);
            pen.B.Paint("MineWhite", White, White.Scaled(0.12f));
            PropArt.BlockText(pen.B, Words, cell, -0.05f - PropArt.DecalLift);
            pen.Metal();
            for (int side = -1; side <= 1; side += 2)
            {
                pen.B.Push().Translate(side * (width * 0.5f - 0.13f), 0f, -0.03f).Box(0.09f, height + 0.06f, 0.1f).Pop();
            }
            pen.B.Pop();
        }

        #endregion

        #region Inside

        /// <summary>One part's inside; null for the parts that have none.</summary>
        public static ArtModel Inner(MineShaft shaft, int part, bool light)
        {
            MineShaft.PartOf(part, out MineShaftPart kind, out double from, out double to);
            if (kind != MineShaftPart.Tunnel) return null;

            Pen pen = Take(shaft, "MineInner" + part, light);
            for (double v = from; v < to - 1e-6; v += Frame)
            {
                int n = BayOf(v);
                Post(pen, n, v);
                for (int side = -1; side <= 1; side += 2)
                {
                    if (HasPocket(pen, side, v)) Pocket(pen, side, n, v);
                    else Side(pen, side, n, v);
                }
                Overhead(pen, n, v);
            }

            float step = light ? SleeperLight : Sleeper;
            pen.Wood();
            for (double v = from + 0.5 * step; v < to; v += step)
            {
                double half = MineShaftShape.RailAcross + 0.62;
                pen.Beam(pen.At(-half, pen.Shaft.Snow(-half, v) + 0.0, v), pen.At(half, pen.Shaft.Snow(half, v) + 0.0, v), 0.26f, 0.13f);
            }
            return pen.B.Build();
        }

        private static int BayOf(double v) => (int)Math.Round((v - MineShaftShape.Portal) / Frame);

        // The frames with a lantern, and on which side it hangs
        private static bool HasLantern(int n, out int side)
        {
            side = ((n / LanternEvery) & 1) == 0 ? 1 : -1;
            return n % LanternEvery == 1;
        }

        // A bay is lit when the frame at either end of it has a lantern
        private static bool IsLit(int n) => HasLantern(n, out _) || HasLantern(n + 1, out _);

        // Two side pockets in every part of the tunnel, one on each side, wherever they fall: in a lit bay
        private static bool HasPocket(Pen pen, int side, double v)
        {
            const int perPart = (int)(MineShaft.TunnelPart / Frame), most = perPart / LanternEvery;
            int n = BayOf(v), part = n / perPart, spot = (int)(pen.Roll(part, side) * (most / 2 - 1)) + (side == pen.Shaft.Ride.Side ? 0 : most / 2);
            return n % perPart == spot * LanternEvery + 1;
        }

        // A frame: two posts, a beam over them and two knees
        private static void Post(Pen pen, int n, double v)
        {
            double roof = pen.Shaft.Roof(v);
            bool lamp = HasLantern(n, out int lampSide);
            if (lamp) pen.Lit();
            else pen.Wood();
            for (int side = -1; side <= 1; side += 2)
            {
                // Hewn by hand: no two lean alike
                double lean = 0.07 * pen.Roll(n, 7 + side);
                pen.Beam(pen.At(side * (Wall + 0.14), pen.Shaft.Snow(side * Wall, v) - 0.4, v), pen.At(side * (Wall + 0.14 + lean), roof + 0.1, v), 0.28f, 0.3f);
                if (!pen.Light) pen.Beam(pen.At(side * (Wall + 0.1), roof - 0.75, v), pen.At(side * (Wall - 0.75), roof + 0.1, v), 0.16f, 0.18f);
            }
            pen.Beam(pen.At(-Wall - 0.3, roof + 0.17, v), pen.At(Wall + 0.3, roof + 0.17, v), 0.34f, 0.32f);
            if (lamp) Lantern(pen, pen.At(lampSide * (Wall - 0.16), roof - 0.95, v), new Vec3(lampSide, 0f, 0f), 1f);
        }

        // One bay's wall: rock, rough, with rubble at its foot, and planks nailed across it from post to post
        private static void Side(Pen pen, int side, int n, double v)
        {
            double w = v + Frame;
            bool lit = IsLit(n);
            if (lit) pen.LitStone();
            else pen.Stone();
            for (int half = 0; half < 2; half++)
            {
                double a = v + half * 0.5 * Frame, b = a + 0.5 * Frame;
                int i = n * 2 + half;
                for (int up = 0; up < 2; up++) pen.Flat(Rough(pen, side, i, up, a), Rough(pen, side, i + 1, up, b), Rough(pen, side, i + 1, up + 1, b), Rough(pen, side, i, up + 1, a), new Vec3(-side, 0f, 0f));

                Vec3 toe = pen.At(side * (Wall - 0.42 + 0.2 * pen.Roll(i, 31 + side)), pen.Shaft.Snow(side * (Wall - 0.4), a) - 0.05, a);
                Vec3 toe2 = pen.At(side * (Wall - 0.42 + 0.2 * pen.Roll(i + 1, 31 + side)), pen.Shaft.Snow(side * (Wall - 0.4), b) - 0.05, b);
                double heel = 0.2 + 0.3 * pen.Roll(i, 41 + side), heel2 = 0.2 + 0.3 * pen.Roll(i + 1, 41 + side);
                pen.Flat(toe, toe2, pen.At(side * (Wall + 0.35), pen.Shaft.Snow(side * Wall, b) + heel2, b), pen.At(side * (Wall + 0.35), pen.Shaft.Snow(side * Wall, a) + heel, a), new Vec3(-side, 1f, 0f));
            }

            const int rows = 4;
            for (int r = 0; r < rows; r++)
            {
                float roll = pen.Roll(n * rows + r, 13 + side);
                if (roll < 0.28f)
                {
                    if (roll < 0.09f && r > 0) Crystals(pen, side, v + 1 + 2 * pen.Roll(n, 17 + r), pen.Shaft.Roof(v) - Room + 0.55 + 0.85 * r, 0.62f, n + r);
                    continue;
                }
                if (pen.Light && (r & 1) == 0) continue;

                if (lit) pen.Lit();
                else pen.Boards();
                double low = 0.45 + 0.84 * r, slip = 0.16 * (pen.Roll(n * rows + r, 23 + side) - 0.5), high = 0.56 + 0.1 * roll;
                double ya = pen.Shaft.Roof(v) - Room + low + slip, yb = pen.Shaft.Roof(w) - Room + low - slip, u = side * (Wall + 0.09);
                Vec3 p = pen.At(u, ya, v), q = pen.At(u, yb, w), s = pen.At(u, yb + high, w), t = pen.At(u, ya + high, v), deep = new Vec3(side * 0.12f, 0f, 0f);
                pen.Flat(p, q, s, t, new Vec3(-side, 0f, 0f));
                pen.Flat(t, s, s + deep, t + deep, Vec3.Up);
                pen.Flat(p, q, q + deep, p + deep, new Vec3(0f, -1f, 0f));
            }
        }

        // A point of the rough rock behind the planks: the same for the bays either side of it
        private static Vec3 Rough(Pen pen, int side, int i, int up, double v)
        {
            double out_ = Wall + 0.24 + 0.34 * pen.Roll(i, 50 + side + 3 * up), roof = pen.Shaft.Roof(v);
            double y = up == 0 ? roof - Room - 0.7 : up == 1 ? roof - 0.45 * Room + 0.5 * pen.Roll(i, 70 + side) : roof + 0.5;
            return pen.At(side * out_, y, v);
        }

        // One bay's roof: rock between the beams, and two boards laid along on top of them
        private static void Overhead(Pen pen, int n, double v)
        {
            double w = v + Frame, a = pen.Shaft.Roof(v), b = pen.Shaft.Roof(w);
            bool lit = IsLit(n);
            if (lit) pen.LitStone();
            else pen.Stone();
            double ma = a + 0.38 + 0.16 * pen.Roll(n, 81), mb = b + 0.38 + 0.16 * pen.Roll(n + 1, 81);
            const double wide = Wall + 0.62;
            pen.Flat(pen.At(-wide, a + 0.36, v), pen.At(0, ma, v), pen.At(0, mb, w), pen.At(-wide, b + 0.36, w), new Vec3(0f, -1f, 0f));
            pen.Flat(pen.At(0, ma, v), pen.At(wide, a + 0.36, v), pen.At(wide, b + 0.36, w), pen.At(0, mb, w), new Vec3(0f, -1f, 0f));

            for (int k = 0; k < (pen.Light ? 1 : 3); k++)
            {
                if (pen.Roll(n * 3 + k, 91) < 0.2f) continue;
                if (lit) pen.Lit();
                else pen.Boards();
                double u = pen.Light ? 0 : (k - 1) * 1.55 + 0.4 * (pen.Roll(n * 3 + k, 92) - 0.5), half = 0.36 + 0.12 * pen.Roll(n * 3 + k, 93);
                Vec3 p = pen.At(u - half, a + 0.33, v), q = pen.At(u + half, a + 0.33, v), r = pen.At(u + half, b + 0.33, w), s = pen.At(u - half, b + 0.33, w);
                pen.Flat(p, q, r, s, new Vec3(0f, -1f, 0f));
            }
        }

        // A pocket in the rock beside the track, behind two bars: a cart left standing in it, and what it was to fetch
        private static void Pocket(Pen pen, int side, int n, double v)
        {
            const double deep = Wall + 2.35, high = 2.75;
            double w = v + Frame, la = pen.Shaft.Roof(v) - Room - 0.35, lb = pen.Shaft.Roof(w) - Room - 0.35, a = v + 0.25, b = w - 0.25;
            double ta = la + 0.35 + high, tb = lb + 0.35 + high, near = side * (Wall + 0.16), far = side * deep;
            var into = new Vec3(-side, 0f, 0f);
            pen.LitStone();
            pen.Flat(pen.At(far, la, a), pen.At(far, lb, b), pen.At(far, tb, b), pen.At(far, ta, a), into);
            pen.Flat(pen.At(near, la, a), pen.At(far, la, a), pen.At(far, ta, a), pen.At(near, ta + 0.2, a), new Vec3(0f, 0f, 1f));
            pen.Flat(pen.At(near, lb, b), pen.At(far, lb, b), pen.At(far, tb, b), pen.At(near, tb + 0.2, b), new Vec3(0f, 0f, -1f));
            pen.Flat(pen.At(near, ta + 0.2, a), pen.At(far, ta, a), pen.At(far, tb, b), pen.At(near, tb + 0.2, b), new Vec3(0f, -1f, 0f));
            pen.Flat(pen.At(near, la + 0.3, a), pen.At(far, la + 0.4, a), pen.At(far, lb + 0.4, b), pen.At(near, lb + 0.3, b), Vec3.Up);

            // Over the opening and beside it the rock goes on
            pen.Flat(pen.At(near, ta + 0.2, v), pen.At(near, tb + 0.2, w), pen.At(near, tb + 1.6, w), pen.At(near, ta + 1.6, v), into);
            pen.Flat(pen.At(near, la - 0.4, v), pen.At(near, la - 0.4, a), pen.At(near, ta + 0.2, a), pen.At(near, ta + 0.2, v), into);
            pen.Flat(pen.At(near, lb - 0.4, b), pen.At(near, lb - 0.4, w), pen.At(near, tb + 0.2, w), pen.At(near, tb + 0.2, b), into);

            // The rough wall of the bays either side stands further back than this one: shut the slit between them, seen from either
            double back = side * (Wall + 0.75);
            for (int end = -1; end <= 1; end += 2)
            {
                double at = end < 0 ? v : w, low = (end < 0 ? la : lb) - 1, high_ = (end < 0 ? ta : tb) + 1.75;
                for (int way = -1; way <= 1; way += 2) pen.Flat(pen.At(near, low, at), pen.At(back, low, at), pen.At(back, high_, at), pen.At(near, high_, at), new Vec3(0f, 0f, way));
            }

            pen.Lit();
            for (int r = 0; r < 2; r++)
            {
                double up = 0.95 + 0.75 * r, u = side * (Wall + 0.08);
                pen.Beam(pen.At(u, la + up, v), pen.At(u, lb + up, w), 0.12f, 0.16f);
            }
            pen.Beam(pen.At(side * (Wall + 0.14), ta + 0.12, v), pen.At(side * (Wall + 0.14), tb + 0.12, w), 0.2f, 0.24f);

            double mid = 0.5 * (v + w), floor = 0.5 * (la + lb) + 0.35;
            CartBody(pen, pen.At(side * (Wall + 1.35), floor, mid), (float)(Math.Atan2(la - lb, Frame) * 180 / Math.PI), n);
            Crystals(pen, side, mid - 1.25, floor + 0.45, 1.1f, n, deep - 0.15);
            Crystals(pen, side, mid + 1.3, floor + 1.6, 0.8f, n + 1, deep - 0.15);
        }

        #endregion

        #region Things

        /// <summary>A lantern hung on something behind it (toward): an iron cap and foot with the glass between them.</summary>
        private static void Lantern(Pen pen, Vec3 at, Vec3 toward, float size)
        {
            pen.B.Push().Translate(at.X, at.Y, at.Z).Scale(size);
            pen.Metal();
            pen.B.Push().Translate(0f, 0.17f, 0f).TaperedBox(0.24f, 0.24f, 0.09f, 0.08f, 0.08f).Pop();
            pen.B.Push().Translate(0f, -0.17f, 0f).Box(0.2f, 0.05f, 0.2f).Pop();
            pen.Beam(new Vec3(0f, 0.34f, 0f), new Vec3(toward.X * 0.3f, 0.36f, toward.Z * 0.3f), 0.05f, 0.05f);
            if (!pen.Light) pen.B.Tube(new Vec3(0f, 0.25f, 0f), new Vec3(0f, 0.36f, 0f), 0.02f, 0.02f, 3);
            pen.Glow();
            pen.B.TaperedBox(0.15f, 0.15f, 0.31f, 0.19f, 0.19f);
            pen.B.Pop();
        }

        private static void Crystal(Pen pen, int which)
        {
            if ((which & 1) == 0) pen.B.Paint("MineTeal", Teal, Teal.Scaled(0.7f), 0.7f);
            else pen.B.Paint("MineViolet", Violet, Violet.Scaled(0.7f), 0.7f);
        }

        /// <summary>A bunch of crystals out of the wall at half the light of a lantern, teal and violet.</summary>
        private static void Crystals(Pen pen, int side, double v, double y, float size, int which, double from = Wall + 0.3)
        {
            Vec3 root = pen.At(side * from, y, v);
            int shards = pen.Light ? 2 : 4;
            for (int i = 0; i < shards; i++)
            {
                Crystal(pen, which + i / 2);
                float up = -0.25f + 1.1f * pen.Roll(which * 4 + i, 101), along = 1.5f * (pen.Roll(which * 4 + i, 102) - 0.5f), length = size * (0.55f + 0.45f * pen.Roll(which * 4 + i, 103));
                Vec3 way = new Vec3(-side, up, along).Normalized();

                // Never as far in as the wall is solid
                float reach = Math.Abs(way.X) * length, most = (float)(from - Wall) + 0.02f;
                if (reach > most) length *= most / reach;
                Vec3 foot = root + new Vec3(0f, 0.12f * (i - 1.5f), 0.14f * ((i & 1) * 2 - 1)), tip = foot + way * length;
                pen.B.Tube(foot, foot + way * (length * 0.62f), size * 0.13f, size * 0.15f, 5, false, false);
                pen.B.Tube(foot + way * (length * 0.62f), tip, size * 0.15f, 0f, 5, false, false);
            }
        }

        // Out in the light by the wall of a cutting, a cart full of crystals: what is to be found in there
        private static void Cart(Pen pen, bool entry)
        {
            pen.Shaft.CartPlace(entry, out double u, out double v);
            double y = pen.Shaft.Snow(u, v), y0 = pen.Shaft.Snow(u, v - 0.8), y1 = pen.Shaft.Snow(u, v + 0.8);
            CartBody(pen, pen.At(u, y + 0.02, v), (float)(Math.Atan2(y0 - y1, 1.6) * 180 / Math.PI), entry ? 0 : 1);
        }

        // An ore cart along z on whatever slope it stands on: an iron tub on two axles, heaped with crystals or with rock
        private static void CartBody(Pen pen, Vec3 at, float lean, int which)
        {
            pen.B.Push().Translate(at.X, at.Y, at.Z).RotateX(lean);
            pen.Metal();
            pen.B.Push().Translate(0f, 0.32f, 0f).Box(0.7f, 0.12f, 1.5f).Pop();
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    pen.B.Tube(new Vec3(side * 0.36f, 0.2f, end * 0.48f), new Vec3(side * 0.46f, 0.2f, end * 0.48f), 0.2f, 0.2f, pen.Light ? 6 : 8);
                }
            }

            // The tub: wider at the top, a rim round it
            pen.B.Push().Translate(0f, 0.38f, 0f).TaperedBox(0.78f, 1.4f, 0.68f, 1.1f, 1.7f).Pop();
            pen.Wood();
            for (int side = -1; side <= 1; side += 2)
            {
                pen.Beam(new Vec3(side * 0.56f, 1.06f, -0.9f), new Vec3(side * 0.56f, 1.06f, 0.9f), 0.1f, 0.12f);
                pen.Beam(new Vec3(-0.6f, 1.06f, side * 0.86f), new Vec3(0.6f, 1.06f, side * 0.86f), 0.1f, 0.12f);
            }

            for (int i = 0; i < (pen.Light ? 3 : 6); i++)
            {
                float x = (i % 3 - 1) * 0.3f, z = (i / 3 - 0.5f) * 0.8f + 0.1f * (i % 2), tall = 0.4f + 0.28f * pen.Roll(which * 6 + i, 111);
                Crystal(pen, which + i % 2);
                var foot = new Vec3(x, 1.0f, z);
                Vec3 tip = foot + new Vec3(x * 0.8f, tall, 0.3f * (pen.Roll(which * 6 + i, 112) - 0.5f));
                pen.B.Tube(foot, foot + (tip - foot) * 0.55f, 0.13f, 0.16f, 5, false, false);
                pen.B.Tube(foot + (tip - foot) * 0.55f, tip, 0.16f, 0f, 5, false, false);
            }
            pen.B.Pop();
        }

        #endregion
    }
}
