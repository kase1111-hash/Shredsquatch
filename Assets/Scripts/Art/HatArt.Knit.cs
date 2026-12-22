using System;

namespace Shredsquatch.Art
{
    // How a hat is knitted: rings of an even number of sides from the brim up, with the cloth's
    // stitches laid along them
    public static partial class HatArt
    {
        // Two sides to a cord, and as many cords as there are columns of stitches in the picture round it
        private const int Sides = 28;

        // One round of the hat: how high and how wide it is, how deep the furrows between its cords are,
        // how far its middle has slipped back, and how far it leans back (degrees) with it
        private readonly struct Round
        {
            public readonly float Y, R, Furrow, Back, Lean;

            public Round(float y, float r, float furrow = 0f, float back = 0f, float lean = 0f)
            {
                Y = y;
                R = r;
                Furrow = furrow;
                Back = back;
                Lean = lean;
            }
        }

        private enum Yarn
        {
            Main,
            Trim,
            Fur
        }

        // The colours a hat is knitted in, and the model it goes to
        private sealed class Wool
        {
            public readonly ModelBuilder B;
            private readonly ArtColor _main, _trim;

            public Wool(ModelBuilder b, ArtColor main, ArtColor trim)
            {
                B = b;
                _main = main;
                _trim = trim;
            }

            public void Take(Yarn yarn)
            {
                switch (yarn)
                {
                    case Yarn.Main: B.Paint(HatPart, _main).Soft(KnitCrease).Texture(ArtTexture.Knit); break;
                    case Yarn.Trim: B.Paint(TrimPart, _trim).Soft(KnitCrease).Texture(ArtTexture.Rib); break;
                    default: B.Paint(PomPart, _trim).Soft(KnitCrease).Texture(ArtTexture.Fleece); break;
                }
            }

            public ArtColor MainColor => _main;
        }

        // What a row of a hat is knitted in: one yarn, or two with points of the first standing up into
        // the second (or hanging down into it)
        private readonly struct Row
        {
            public readonly Yarn Below, Above;

            public Row(Yarn below, Yarn above)
            {
                Below = below;
                Above = above;
            }

            public static implicit operator Row(Yarn yarn) => new Row(yarn, yarn);
        }

        /// <summary>
        /// Knit the rounds together: rows has one entry less than rounds. Each quad of a row is cut along
        /// one of its diagonals, this way and that by turns, which is what makes the points of a row in
        /// two yarns and costs nothing in a plain one. columns is how many columns of stitches go round,
        /// stitch how tall one is.
        /// </summary>
        private static void Knit(Wool wool, Round[] rounds, Row[] rows, int columns, float stitch)
        {
            ModelBuilder b = wool.B;
            float v = 0f;
            for (int i = 0; i + 1 < rounds.Length; i++)
            {
                Round low = rounds[i], high = rounds[i + 1];
                float dy = high.Y - low.Y, dz = high.Back - low.Back, dr = high.R - low.R;
                float next = v + MathF.Sqrt(dy * dy + dz * dz + dr * dr) / stitch;
                for (int j = 0; j < Sides; j++)
                {
                    Vec3 a = On(low, j), c = On(low, j + 1), d = On(high, j + 1), e = On(high, j);

                    // Counted from the middle of a side, so that a cord's ridge is the middle of a stitch
                    float u0 = ColumnAt(j, columns), u1 = ColumnAt(j + 1, columns);
                    Vec2 ua = Cloth(u0, v), uc = Cloth(u1, v), ud = Cloth(u1, next), ue = Cloth(u0, next);
                    if (((i + j) & 1) == 0)
                    {
                        wool.Take(rows[i].Below);
                        b.Triangle(a, c, d, ua, uc, ud);
                        wool.Take(rows[i].Above);
                        b.Triangle(a, d, e, ua, ud, ue);
                    }
                    else
                    {
                        wool.Take(rows[i].Below);
                        b.Triangle(a, c, e, ua, uc, ue);
                        wool.Take(rows[i].Above);
                        b.Triangle(c, d, e, uc, ud, ue);
                    }
                }
                v = next;
            }
        }

        // The corner between sides j - 1 and j: from +Z round by +X, every other one on a cord
        private static Vec3 On(in Round round, int j)
        {
            float angle = MathF.PI * 2f * j / Sides;
            float r = round.R + ((j & 1) == 0 ? round.Furrow : -round.Furrow);
            float x = MathF.Sin(angle) * r, z = MathF.Cos(angle) * r;
            if (round.Lean == 0f) return new Vec3(x, round.Y, -round.Back + z);

            float lean = round.Lean * MathF.PI / 180f;
            return new Vec3(x, round.Y + z * MathF.Sin(lean), -round.Back + z * MathF.Cos(lean));
        }

        private static float ColumnAt(int j, int columns) => (float)j * columns / Sides + 0.5f;

        // Counted in stitches, as the knit's and the rib's tile hold them
        private static Vec2 Cloth(float columns, float rows)
        {
            return new Vec2(columns / ArtTextureArt.KnitStitches, rows / ArtTextureArt.KnitStitches);
        }

        /// <summary>
        /// A soft slab of cloth hanging from the origin, width by height, facing +Z, with rounded corners
        /// below. bend is how far its sides curl back, narrow how much of its width it loses on the way down.
        /// </summary>
        private static void Flap(Wool wool, Yarn face, Yarn lining, float width, float height, float thick, float bend, float narrow, float stitch)
        {
            const int Across = 4, Down = 3;
            ModelBuilder b = wool.B;
            var front = new Vec3[(Down + 1) * (Across + 1)];
            var back = new Vec3[front.Length];
            for (int i = 0; i <= Down; i++)
            {
                float t = (float)i / Down;                              // 0 at the seam, 1 at the end of the flap
                float half = width * 0.5f * (1f - narrow * t * t) * MathF.Sqrt(MathF.Max(0.06f, 1f - MathF.Pow(t, 6f)));
                for (int j = 0; j <= Across; j++)
                {
                    float s = (float)j / Across * 2f - 1f;
                    float x = s * half, y = -height * (t - 0.06f * t * s * s);
                    float z = -bend * s * s;
                    // Fullest in the middle, thin at the seam where it goes in under the brim
                    float puff = thick * (1f - 0.55f * MathF.Max(s * s * s * s, t * t * t * t)) * MathF.Min(1f, 0.45f + 1.8f * t);
                    front[i * (Across + 1) + j] = new Vec3(x, y, z + puff);
                    back[i * (Across + 1) + j] = new Vec3(x, y, z);
                }
            }

            for (int i = 0; i < Down; i++)
            {
                for (int j = 0; j < Across; j++)
                {
                    int k = i * (Across + 1) + j;
                    wool.Take(face);
                    Patch(b, front[k], front[k + 1], front[k + Across + 2], front[k + Across + 1], stitch, false);
                    wool.Take(lining);
                    Patch(b, back[k], back[k + 1], back[k + Across + 2], back[k + Across + 1], stitch, true);
                }
            }

            // The edge: down one side, along the end and up the other
            wool.Take(lining);
            for (int i = 0; i < Down; i++)
            {
                int l = i * (Across + 1), r = l + Across;
                Patch(b, back[l], front[l], front[l + Across + 1], back[l + Across + 1], stitch, false);
                Patch(b, front[r], back[r], back[r + Across + 1], front[r + Across + 1], stitch, false);
            }
            for (int j = 0; j < Across; j++)
            {
                int k = Down * (Across + 1) + j;
                Patch(b, front[k], front[k + 1], back[k + 1], back[k], stitch, false);
            }
        }

        // A patch of cloth seen from its front with a top left, d bottom left; its stitches stand upright
        private static void Patch(ModelBuilder b, Vec3 a, Vec3 c, Vec3 d, Vec3 e, float stitch, bool turned)
        {
            Vec2 ua = Upright(a, stitch), uc = Upright(c, stitch), ud = Upright(d, stitch), ue = Upright(e, stitch);
            if (turned)
            {
                b.Triangle(a, c, d, ua, uc, ud);
                b.Triangle(a, d, e, ua, ud, ue);
            }
            else
            {
                b.Triangle(a, d, c, ua, ud, uc);
                b.Triangle(a, e, d, ua, ue, ud);
            }
        }

        private static Vec2 Upright(Vec3 p, float stitch)
        {
            return Cloth((p.X + p.Z) / stitch + 0.5f, p.Y / stitch);
        }

        // One braid from the end of a flap: squashed knots one under the other, and a tassel. The braids
        // are modelled round TiesAnchor, which is as high as the flaps' ends.
        private static void Braid(Wool wool, int side)
        {
            const int Knots = 3;
            const float KnotHeight = 0.032f;
            ModelBuilder b = wool.B;
            b.Push().Translate(side * FlapX, 0.004f, 0f);
            for (int i = 0; i < Knots; i++)
            {
                wool.Take((i & 1) == 0 ? Yarn.Main : Yarn.Trim);
                b.Push().Translate(0f, -KnotHeight * (i + 0.5f), 0f).RotateZ((i & 1) == 0 ? 22f : -22f);
                Bead(b, 0.0165f, KnotHeight * 0.72f, 5);
                b.Pop();
            }
            wool.Take(Yarn.Trim);
            b.Push().Translate(0f, -KnotHeight * Knots, 0f);
            Tassel(b, 0.0095f, 0.022f, 0.048f, 5);
            b.Pop();
            b.Pop();
        }

        // A ball of cut yarn: a small ball with a tuft pulled out of every face of it, no two as far
        private static void Tufts(ModelBuilder b, float radius)
        {
            var core = new ModelBuilder("Core");
            core.Ball(radius * 0.93f, 1);
            ArtPart ball = core.Build().Parts[0];
            var random = new ArtRandom(77);
            for (int i = 0; i < ball.Vertices.Count; i += 3)
            {
                Vec3 p = ball.Vertices[i], q = ball.Vertices[i + 1], r = ball.Vertices[i + 2];
                Vec3 lean = new Vec3(random.Range(-1f, 1f), random.Range(-1f, 1f), random.Range(-1f, 1f)) * (radius * 0.1f);
                Vec3 tip = (p + q + r).Normalized() * (radius * random.Range(1f, 1.1f)) + lean;
                b.Triangle(p, q, tip, p + q);
                b.Triangle(q, r, tip, q + r);
                b.Triangle(r, p, tip, r + p);
            }
        }

        // A soft bead round the Y axis: pointed at both ends, widest in the middle
        private static void Bead(ModelBuilder b, float radius, float half, int sides)
        {
            Turned(b, sides, 0.02f, -half, 0f, -half * 0.45f, radius * 0.92f, half * 0.45f, radius * 0.92f, half, 0f);
        }

        private static void Tassel(ModelBuilder b, float top, float bottom, float length, int sides)
        {
            Turned(b, sides, 0.012f, -length * 0.9f, 0f, -length, bottom, -length * 0.35f, top * 1.35f, -length * 0.2f, top, 0f, top * 1.2f, length * 0.08f, 0f);
        }

        // A solid of revolution through (height, radius) pairs from the bottom up, with cloth on it
        private static void Turned(ModelBuilder b, int sides, float stitch, params float[] heightRadius)
        {
            for (int i = 0; i + 3 < heightRadius.Length; i += 2)
            {
                float y0 = heightRadius[i], r0 = heightRadius[i + 1], y1 = heightRadius[i + 2], r1 = heightRadius[i + 3];
                float along = MathF.Abs(y1 - y0) + MathF.Abs(r1 - r0);
                float v0 = y0 / stitch, v1 = v0 + along / stitch;
                for (int j = 0; j < sides; j++)
                {
                    float a0 = MathF.PI * 2f * j / sides, a1 = MathF.PI * 2f * (j + 1) / sides;
                    Vec3 d0 = new Vec3(MathF.Sin(a0), 0f, MathF.Cos(a0)), d1 = new Vec3(MathF.Sin(a1), 0f, MathF.Cos(a1));
                    Vec3 a = d0 * r0 + new Vec3(0f, y0, 0f), c = d1 * r0 + new Vec3(0f, y0, 0f);
                    Vec3 d = d1 * r1 + new Vec3(0f, y1, 0f), e = d0 * r1 + new Vec3(0f, y1, 0f);
                    b.Triangle(a, c, d, Cloth(j, v0), Cloth(j + 1, v0), Cloth(j + 1, v1));
                    b.Triangle(a, d, e, Cloth(j, v0), Cloth(j + 1, v1), Cloth(j, v1));
                }
            }
        }
    }
}
