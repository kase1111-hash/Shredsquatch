using System;

namespace Shredsquatch.Art
{
    // Shapes drawn straight on the smooth body: a costume's fur, fluff and tailoring. Whatever is made of
    // them goes on with AddFitted (or on the head), so that nothing refits it a second time.
    public static partial class RiderGearArt
    {
        // A place on a round piece of the body: degrees round it, how far along it, and how far off its skin
        private delegate Vec3 Surface(float azimuth, float along, float proud);

        // Round the torso: 0 the middle of the chest, 90 the rider's right
        private static Surface OnTorso(float girth) => OnLoft(RiderBodyPiece.Torso, girth);

        // Round a limb, down from its nearer joint: 0 the point of the elbow or the kneecap
        private static Surface OnLoft(RiderBodyPiece piece, float girth)
        {
            BodyLoft loft = RiderBodyArt.Loft(piece);
            return (azimuth, along, proud) =>
            {
                BodySection s = RiderBodyArt.At(loft, along, girth);
                float a = azimuth * MathF.PI / 180f;
                return new Vec3(s.Cx + (s.A + proud) * MathF.Sin(a), along, s.Cz + (s.B + proud) * MathF.Cos(a));
            };
        }

        // A sheet of quads over a surface, seen from outside it: s and t run 0 to 1, at gives the place for
        // both and out the way it faces there
        private static void Sheet(ModelBuilder b, int across, int up, Func<float, float, Vec3> at, Func<Vec3, Vec3> outward)
        {
            for (int i = 0; i < across; i++)
            {
                float s0 = (float)i / across, s1 = (float)(i + 1) / across;
                for (int j = 0; j < up; j++)
                {
                    float t0 = (float)j / up, t1 = (float)(j + 1) / up;
                    Vec3 p00 = at(s0, t0), p10 = at(s1, t0), p11 = at(s1, t1), p01 = at(s0, t1);
                    Vec3 way = outward((p00 + p10 + p11 + p01) * 0.25f);
                    b.Triangle(p00, p10, p11, way);
                    b.Triangle(p00, p11, p01, way);
                }
            }
        }

        private static Vec3 FromAxis(Vec3 p) => new Vec3(p.X, 0f, p.Z);

        // A row of locks of fur round a surface, lying the way along runs (or against it, with a length below
        // zero): each starts at the skin, swells and ends in a point that stands off by flare. Rows that lie
        // over each other like tiles are a pelt, and their points are its outline.
        private static void Locks(ModelBuilder b, Surface on, float from, float to, int count, float along, float length, float flare, int seed, float sunk = 0.004f)
        {
            var random = new ArtRandom(seed);
            float step = (to - from) / count;
            for (int i = 0; i < count; i++)
            {
                float middle = from + step * (i + 0.5f), long1 = length * random.Range(0.75f, 1.2f), aside = step * random.Range(-0.3f, 0.3f);
                Vec3 left = on(middle - step * 0.62f, along, -sunk), right = on(middle + step * 0.62f, along, -sunk);
                Vec3 ridge = on(middle, along + length * 0.3f, flare * 0.62f);
                Vec3 lowLeft = on(middle - step * 0.5f, along + long1 * 0.45f, flare * 0.18f), lowRight = on(middle + step * 0.5f, along + long1 * 0.45f, flare * 0.18f);
                Vec3 tip = on(middle + aside, along + long1, flare * random.Range(0.8f, 1.15f));
                Vec3 way = on(middle, along, 1f) - on(middle, along, 0f);
                b.Triangle(left, ridge, right, way);
                b.Triangle(left, lowLeft, ridge, way);
                b.Triangle(right, ridge, lowRight, way);
                b.Triangle(lowLeft, tip, ridge, way);
                b.Triangle(lowRight, ridge, tip, way);
            }
        }

        // A roll of fluff along a line (closed when loop): round, thick by radius and lumpy, its inside left
        // out where nobody sees it. out is the way away from what it lies on.
        private static void Fluff(ModelBuilder b, int pieces, bool loop, float radius, float lumps, int seed, Func<float, Vec3> line, Func<Vec3, Vec3> outward)
        {
            const int Round = 4;
            var random = new ArtRandom(seed);
            int stations = loop ? pieces : pieces + 1;
            var ring = new Vec3[stations][];
            for (int i = 0; i < stations; i++)
            {
                float t = (float)i / pieces, d = 0.5f / pieces;
                Vec3 at = line(t), along = (line(loop ? (t + d) % 1f : MathF.Min(1f, t + d)) - line(loop ? (t - d + 1f) % 1f : MathF.Max(0f, t - d))).Normalized();
                Vec3 off = outward(at);
                off = (off - along * Vec3.Dot(off, along)).Normalized();
                Vec3 side = Vec3.Cross(along, off);
                float thick = radius * (1f + ((i & 1) == 0 ? lumps : -lumps));
                if (!loop && (i == 0 || i == stations - 1)) thick *= 0.7f;
                ring[i] = new Vec3[Round + 1];
                for (int k = 0; k <= Round; k++)
                {
                    float a = (-125f + 250f * k / Round) * MathF.PI / 180f, r = thick * random.Range(1f - lumps * 0.6f, 1f + lumps * 0.6f);
                    ring[i][k] = at + off * (MathF.Cos(a) * r) + side * (MathF.Sin(a) * r);
                }
            }
            for (int i = 0; i < pieces; i++)
            {
                Vec3[] from = ring[i], to = ring[(i + 1) % stations];
                Vec3 centre = (from[0] + from[Round] + to[0] + to[Round]) * 0.25f;
                for (int k = 0; k < Round; k++)
                {
                    Vec3 way = (from[k] + from[k + 1] + to[k] + to[k + 1]) * 0.25f - centre;
                    Quad(b, from[k], from[k + 1], to[k + 1], to[k], way);
                }
                if (loop) continue;
                if (i == 0) Fan(b, from, from[0] - to[0]);
                if (i == pieces - 1) Fan(b, to, to[0] - from[0]);
            }
        }

        private static void Fan(ModelBuilder b, Vec3[] rim, Vec3 outward)
        {
            for (int k = 1; k + 1 < rim.Length; k++) b.Triangle(rim[0], rim[k], rim[k + 1], outward);
        }

        // A round thing swept along a bent line in the plane the head and the back are cut in: at each
        // station how high, how far ahead, and how thick, all closed in a point at the end
        private static void Bend(ModelBuilder b, int sides, params float[] heightAheadRadius)
        {
            int stations = heightAheadRadius.Length / 3;
            Vec3 Centre(int i) => new Vec3(0f, heightAheadRadius[i * 3], heightAheadRadius[i * 3 + 1]);
            Vec3 Point(int i, int k)
            {
                Vec3 along = (Centre(Math.Min(i + 1, stations - 1)) - Centre(Math.Max(i - 1, 0))).Normalized();
                Vec3 right = new Vec3(1f, 0f, 0f), up = Vec3.Cross(along, right);
                float a = MathF.PI * 2f * k / sides, r = heightAheadRadius[i * 3 + 2];
                return Centre(i) + right * (MathF.Sin(a) * r) + up * (MathF.Cos(a) * r);
            }
            for (int i = 0; i + 1 < stations; i++)
            {
                Vec3 middle = (Centre(i) + Centre(i + 1)) * 0.5f;
                for (int k = 0; k < sides; k++)
                {
                    Vec3 p0 = Point(i, k), p1 = Point(i, k + 1), p2 = Point(i + 1, k + 1), p3 = Point(i + 1, k);
                    Quad(b, p0, p1, p2, p3, (p0 + p1 + p2 + p3) * 0.25f - middle);
                }
            }
        }
    }
}
