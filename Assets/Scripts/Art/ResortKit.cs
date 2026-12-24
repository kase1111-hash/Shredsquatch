using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// A ModelBuilder that paints with ResortSheet: solids in an ink, and flat pieces of its pictures on walls.
    /// Build folds it all into the one part the sheet's material is for. No engine.
    /// </summary>
    public sealed class ResortKit
    {
        public readonly ModelBuilder B;

        public ResortKit(string name)
        {
            B = new ModelBuilder(name);
        }

        public ArtModel Build() => ResortSheet.Fold(B.Build());

        /// <summary>What is drawn next is all of this colour.</summary>
        public ModelBuilder Ink(ResortInk ink) => B.Paint(ResortSheet.PaintOf(ink), Plain, ResortSheet.Smoothness);

        private static readonly ArtColor Plain = new ArtColor(1f, 1f, 1f);

        /// <summary>
        /// An upright (or any flat) face as whoever stands before it sees it: O its middle at the bottom, R to their right,
        /// U up, N toward them.
        /// </summary>
        public readonly struct Face
        {
            public readonly Vec3 O, R, U, N;

            public Face(Vec3 origin, Vec3 normal)
            {
                O = origin;
                N = normal;
                U = Vec3.Up;
                R = Vec3.Cross(Vec3.Up, normal * -1f);
            }

            public Face(Vec3 origin, Vec3 right, Vec3 up)
            {
                O = origin;
                R = right;
                U = up;
                N = Vec3.Cross(up, right);
            }

            public Vec3 At(float u, float v, float n = 0f) => O + R * u + U * v + N * n;
        }

        /// <summary>A rectangle of a colour on a face, from (u0, v0) to (u1, v1), n in front of it.</summary>
        public void Rect(in Face f, float u0, float v0, float u1, float v1, ResortInk ink, float n = 0f)
        {
            Ink(ink);
            Quad(f.At(u0, v0, n), f.At(u0, v1, n), f.At(u1, v1, n), f.At(u1, v0, n), f.N);
        }

        /// <summary>A picture on a face.</summary>
        public void Picture(in Face f, float u0, float v0, float u1, float v1, ResortTile tile, float n = 0f) => Picture(f, u0, v0, u1, v1, ResortSheet.Of(tile), n);

        public void Picture(in Face f, float u0, float v0, float u1, float v1, in ResortSheet.Piece p, float n = 0f)
        {
            B.Paint(ResortSheet.SheetPart, Plain, ResortSheet.Smoothness);
            Vec3 bl = f.At(u0, v0, n), tl = f.At(u0, v1, n), tr = f.At(u1, v1, n), br = f.At(u1, v0, n);
            var a = new Vec2(p.U0, p.V0);
            var c = new Vec2(p.U1, p.V1);
            B.Triangle(bl, tl, tr, a, new Vec2(p.U0, p.V1), c);
            B.Triangle(bl, tr, br, a, c, new Vec2(p.U1, p.V0));
        }

        /// <summary>A flat piece in the ink last asked for, looking the way outward points.</summary>
        public void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            B.Triangle(a, b, c, outward);
            B.Triangle(a, c, d, outward);
        }

        /// <summary>A box from corner to corner without its underside, in an ink.</summary>
        public void Block(ResortInk ink, float x0, float y0, float z0, float x1, float y1, float z1, bool under = false)
        {
            Ink(ink);
            Vec3 a = P(x0, y0, z0), b = P(x1, y0, z0), c = P(x1, y0, z1), d = P(x0, y0, z1);
            Vec3 e = P(x0, y1, z0), f = P(x1, y1, z0), g = P(x1, y1, z1), h = P(x0, y1, z1);
            Quad(a, e, f, b, P(0, 0, -1));
            Quad(d, h, g, c, P(0, 0, 1));
            Quad(a, e, h, d, P(-1, 0, 0));
            Quad(b, f, g, c, P(1, 0, 0));
            Quad(e, f, g, h, P(0, 1, 0));
            if (under) Quad(a, b, c, d, P(0, -1, 0));
        }

        /// <summary>A little lit lantern: a dark cap on a glowing box.</summary>
        public void Lantern(float x, float y, float z, float size = 0.3f, ResortInk glow = ResortInk.Lamp, bool under = true)
        {
            float h = size * 0.5f;
            Ink(glow);
            B.Push().Translate(x, y, z).Sleeve(size, size * 1.3f, size).Pop();
            Ink(ResortInk.Charcoal);
            B.Push().Translate(x, y + size * 0.65f, z).Cone(size * 0.95f, 0f, size * 0.6f, 4, false).Pop();
            if (!under) return;
            Ink(glow);
            Quad(P(x - h, y - size * 0.65f, z - h), P(x + h, y - size * 0.65f, z - h), P(x + h, y - size * 0.65f, z + h), P(x - h, y - size * 0.65f, z + h), P(0, -1, 0));
        }

        public static Vec3 P(float x, float y, float z) => new Vec3(x, y, z);
    }
}
