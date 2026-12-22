using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Surfaces stretched over rows of points: what the board, the boots and the bindings are made of,
    /// where a box or a tube would show as one.
    /// </summary>
    internal static class ArtSheet
    {
        /// <summary>
        /// The faces between rows of equally many points. Seen from outside, with row 0 below and row 1
        /// above it, the points of a row run from left to right (from right to left with inside set).
        /// closed joins the last point of every row to its first.
        /// </summary>
        public static void Skin(ModelBuilder b, Vec3[][] rows, bool closed = false, bool inside = false)
        {
            for (int i = 0; i + 1 < rows.Length; i++) Strip(b, rows[i], rows[i + 1], closed, inside);
        }

        /// <summary>One row of faces between a lower and an upper line of points (see Skin).</summary>
        public static void Strip(ModelBuilder b, Vec3[] low, Vec3[] high, bool closed = false, bool inside = false)
        {
            int count = closed ? low.Length : low.Length - 1;
            for (int j = 0; j < count; j++)
            {
                int k = (j + 1) % low.Length;
                if (inside) Quad(b, low[k], low[j], high[j], high[k]);
                else Quad(b, low[j], low[k], high[k], high[j]);
            }
        }

        /// <summary>
        /// Four corners as they are seen from outside: bottom left, bottom right, top right, top left. It
        /// is folded along its shorter diagonal, so that a bent one stays as smooth as it can be.
        /// </summary>
        public static void Quad(ModelBuilder b, Vec3 bottomLeft, Vec3 bottomRight, Vec3 topRight, Vec3 topLeft)
        {
            if ((topRight - bottomLeft).Length <= (topLeft - bottomRight).Length)
            {
                Face(b, bottomLeft, topRight, bottomRight);
                Face(b, bottomLeft, topLeft, topRight);
            }
            else
            {
                Face(b, bottomLeft, topLeft, bottomRight);
                Face(b, topLeft, topRight, bottomRight);
            }
        }

        /// <summary>A triangle that faces the way cross(b - a, c - a) points.</summary>
        public static void Face(ModelBuilder b, Vec3 p, Vec3 q, Vec3 r)
        {
            b.Triangle(p, q, r, Vec3.Cross(q - p, r - p));
        }

        /// <summary>
        /// A block with its top drawn in: middle of its foot, its three directions (right, up and forward,
        /// each a unit long), its size along them, and how much the top is drawn in on every side. The
        /// foot stays open unless it is closed: most stand on something.
        /// </summary>
        public static void Block(ModelBuilder b, Vec3 foot, Vec3 right, Vec3 up, Vec3 forward, float width, float height, float length, float drawIn, bool closed = false)
        {
            Vec3 x = right * (width * 0.5f), z = forward * (length * 0.5f), y = up * height;
            Vec3 tx = right * MathF.Max(0f, width * 0.5f - drawIn), tz = forward * MathF.Max(0f, length * 0.5f - drawIn);
            Vec3 a0 = foot - x - z, b0 = foot + x - z, c0 = foot + x + z, d0 = foot - x + z;
            Vec3 a1 = foot + y - tx - tz, b1 = foot + y + tx - tz, c1 = foot + y + tx + tz, d1 = foot + y - tx + tz;
            Quad(b, a0, b0, b1, a1);
            Quad(b, b0, c0, c1, b1);
            Quad(b, c0, d0, d1, c1);
            Quad(b, d0, a0, a1, d1);
            Quad(b, a1, b1, c1, d1);
            if (closed) Quad(b, d0, c0, b0, a0);
        }
    }
}
