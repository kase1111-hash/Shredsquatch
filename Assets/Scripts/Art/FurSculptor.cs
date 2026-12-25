using System;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Models a shaggy piece of a body: smooth surfaces (lofts, tubes, patches, horns) that are pushed into
    /// shape, and then locks of fur planted on them. The surfaces come first and share one smoothing (Settle);
    /// a lock is lit as the body under it is, so that it reads as fur and not as a spike, and only its outline
    /// stands off. Its places on the picture are SasquatchCoat's.
    /// </summary>
    internal sealed class FurSculptor
    {
        /// <summary>A surface of rows by sides that closes round: where locks can be planted.</summary>
        internal readonly struct Sheet
        {
            public readonly int First, Rows, Sides;

            public Sheet(int first, int rows, int sides)
            {
                First = first;
                Rows = rows;
                Sides = sides;
            }
        }

        public readonly BodyMesh Mesh = new BodyMesh();

        private ArtRandom _random;

        public FurSculptor(int seed)
        {
            _random = new ArtRandom(seed);
        }

        #region Surfaces

        /// <summary>
        /// A loft (RiderBodyArt's: rings up +Y, rounded ends), turned by place when there is one; mirrors says that
        /// place turns it inside out. dress gives a point its place on the picture, by the point before it was
        /// placed and how far round it is: 0 in front (+Z), a quarter on +X, a half behind.
        /// </summary>
        public Sheet Loft(BodyLoft loft, Func<Vec3, float, Vec2> dress, Func<Vec3, Vec3> place = null, bool mirrors = false)
        {
            BodyMesh made = RiderBodyArt.BuildLoft(loft);
            int first = Mesh.Vertices.Count, rows = (made.Vertices.Count - 2) / loft.Sides;
            for (int i = 0; i < made.Vertices.Count; i++)
            {
                bool end = i == 0 || i == made.Vertices.Count - 1;
                float round = end ? 0.5f : (i - 1) % loft.Sides / (float)loft.Sides;
                Add(place != null ? place(made.Vertices[i]) : made.Vertices[i], dress(made.Vertices[i], round));
            }
            for (int i = 0; i < made.Triangles.Count; i += 3)
            {
                Mesh.Triangles.Add(first + made.Triangles[i]);
                Mesh.Triangles.Add(first + made.Triangles[i + (mirrors ? 2 : 1)]);
                Mesh.Triangles.Add(first + made.Triangles[i + (mirrors ? 1 : 2)]);
            }
            return new Sheet(first + 1, rows, loft.Sides);
        }

        /// <summary>A round thing along a bent line, thick as radii say, its end rounded off: a finger, a toe.</summary>
        public void Tube(Vec3[] line, float[] radii, int sides, Func<float, float, Vec2> dress)
        {
            int first = Mesh.Vertices.Count, count = line.Length;
            Vec3 across = default;
            for (int i = 0; i < count; i++)
            {
                Vec3 along = (line[Math.Min(i + 1, count - 1)] - line[Math.Max(i - 1, 0)]).Normalized();
                if (i == 0) across = Vec3.Cross(along, MathF.Abs(along.X) < 0.8f ? new Vec3(1f, 0f, 0f) : Vec3.Up).Normalized();
                across = (across - along * Vec3.Dot(across, along)).Normalized();
                Vec3 other = Vec3.Cross(along, across);
                for (int j = 0; j < sides; j++)
                {
                    float a = 2f * MathF.PI * j / sides;
                    Add(line[i] + across * (radii[i] * MathF.Cos(a)) + other * (radii[i] * MathF.Sin(a)), dress(i / (float)count, j / (float)sides));
                }
            }
            Vec3 way = (line[count - 1] - line[count - 2]).Normalized();
            Add(line[count - 1] + way * (radii[count - 1] * 0.6f), dress(1f, 0f));
            Wind(first, count, sides);
        }

        /// <summary>A claw, a tooth, a tusk: a point that bends as it goes, in one of the picture's plain strips.</summary>
        public void Horn(Vec3 root, Vec3 way, Vec3 bend, float length, float radius, int sides, int steps, float strip)
        {
            int first = Mesh.Vertices.Count;
            way = way.Normalized();
            Vec3 across = Vec3.Cross(way, MathF.Abs(way.X) < 0.8f ? new Vec3(1f, 0f, 0f) : Vec3.Up).Normalized();
            Vec3 other = Vec3.Cross(way, across);
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps, r = radius * (1f - t * t * 0.75f);
                Vec3 middle = root + way * (length * t) + bend * (length * t * t);
                for (int j = 0; j < sides; j++)
                {
                    float a = 2f * MathF.PI * j / sides;
                    Add(middle + across * (r * MathF.Cos(a)) + other * (r * MathF.Sin(a)), new Vec2(strip, 0.06f + 0.4f * t));
                }
            }
            Add(root + way * length + bend * length, new Vec2(strip, 0.5f));
            Wind(first, steps, sides);
        }

        // Rings of sides and a point on the last: turned to face out, whichever way the rings run
        private void Wind(int first, int rings, int sides)
        {
            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < sides; j++)
                {
                    int a = first + i * sides + j, b = first + i * sides + (j + 1) % sides, c = a + sides, d = b + sides;
                    Triangle(a, b, d);
                    Triangle(a, d, c);
                }
            }
            int last = first + (rings - 1) * sides, tip = first + rings * sides;
            for (int j = 0; j < sides; j++) Triangle(last + j, last + (j + 1) % sides, tip);
        }

        /// <summary>
        /// A sheet with edges, columns by rows of squares: at gives the point and its place on the picture for
        /// across and up, each from 0 to 1. It faces the way that across turns to up about (+Z for +X and +Y).
        /// </summary>
        public void Patch(int columns, int rows, Func<float, float, (Vec3 point, Vec2 uv)> at)
        {
            int first = Mesh.Vertices.Count, wide = columns + 1;
            for (int i = 0; i <= rows; i++)
            {
                for (int j = 0; j <= columns; j++)
                {
                    (Vec3 point, Vec2 uv) = at(j / (float)columns, i / (float)rows);
                    Add(point, uv);
                }
            }
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < columns; j++)
                {
                    int a = first + i * wide + j;
                    // Where a row draws together to a point, half of each square is nothing
                    if (!Same(a, a + 1)) Triangle(a, a + 1, a + wide + 1);
                    if (!Same(a + wide, a + wide + 1)) Triangle(a, a + wide + 1, a + wide);
                }
            }
        }

        private bool Same(int a, int b) => (Mesh.Vertices[a] - Mesh.Vertices[b]).Length < 1e-5f;

        /// <summary>
        /// Press a thumb into the clay, or out of it: everything of a sheet near middle goes by, the less the
        /// further it is (size: how far, on each axis).
        /// </summary>
        public void Push(Sheet sheet, Vec3 middle, Vec3 size, Vec3 by)
        {
            int count = sheet.Rows * sheet.Sides;
            for (int i = sheet.First; i < sheet.First + count; i++)
            {
                Vec3 v = Mesh.Vertices[i];
                float x = (v.X - middle.X) / size.X, y = (v.Y - middle.Y) / size.Y, z = (v.Z - middle.Z) / size.Z;
                Mesh.Vertices[i] = v + by * MathF.Exp(-(x * x + y * y + z * z));
            }
        }

        /// <summary>The same on both sides at once.</summary>
        public void PushPair(Sheet sheet, Vec3 middle, Vec3 size, Vec3 by)
        {
            Push(sheet, middle, size, by);
            Push(sheet, new Vec3(-middle.X, middle.Y, middle.Z), size, new Vec3(-by.X, by.Y, by.Z));
        }

        /// <summary>The surfaces are done: light them smoothly. Locks are planted after this.</summary>
        public void Settle() => RiderBodyArt.SmoothNormals(Mesh);

        #endregion

        #region Fur

        /// <summary>
        /// A row of locks round a sheet at a row of it (which may lie between two), from a turn to another (0 in
        /// front, a half behind), each length long and up to width across, standing off by lift at its tip. down is
        /// +1 where the fur grows with the rows and -1 where it grows against them.
        /// </summary>
        public void Locks(Sheet sheet, float row, int count, float from, float to, float length, float width, float lift, int down, float shade = 0f)
        {
            bool whole = to - from > 0.999f;
            for (int i = 0; i < count; i++)
            {
                float t = whole ? (i + 0.35f * (Next() - 0.5f)) / count : count == 1 ? 0.5f : (i + 0.3f * (Next() - 0.5f)) / (count - 1);
                float turn = from + (to - from) * t;
                float size = 0.82f + 0.36f * Next();
                Lock(sheet, row + 0.35f * (Next() - 0.5f), turn, length * size, width * (0.85f + 0.3f * Next()), lift * (0.7f + 0.6f * Next()), down, shade);
            }
        }

        /// <summary>One lock on a sheet, growing out of it along its rows.</summary>
        public void Lock(Sheet sheet, float row, float turn, float length, float width, float lift, int down, float shade = 0f)
        {
            Sample(sheet, row, turn, out Vec3 at, out Vec3 normal, out Vec3 along, out Vec2 uv);
            Lock(at, normal, along * down, length, width, lift, uv.X + shade, uv.Y);
        }

        /// <summary>
        /// One lock: flat and pointed, ridged along its middle, rising out of the body and falling back along way.
        /// </summary>
        public void Lock(Vec3 at, Vec3 normal, Vec3 way, float length, float width, float lift, float u, float v)
        {
            normal = normal.Normalized();
            way = (way - normal * Vec3.Dot(way, normal)).Normalized();
            Vec3 side = Vec3.Cross(way, normal);
            float half = width * 0.5f, thick = width * 0.22f, sway = (Next() - 0.5f) * width * 0.9f;
            Vec3 root = at - way * (length * 0.12f) - normal * (thick * 1.1f);
            Vec3 middle = at + way * (length * 0.5f) + normal * (lift * 0.62f) + side * (sway * 0.3f);
            Vec3 tip = at + way * length + normal * lift + side * sway;

            u = Math.Clamp(u + 0.05f * (Next() - 0.4f), 0.012f, SasquatchCoat.FurEnd - 0.012f);
            float du = MathF.Min(0.8f * half / SasquatchCoat.MetresAcross, MathF.Min(u - 0.004f, SasquatchCoat.FurEnd - 0.004f - u));
            float dv = 0.8f * length / SasquatchCoat.MetresDown;

            int first = Mesh.Vertices.Count;
            Plant(root - side * half, normal - side * 0.75f, new Vec2(u - du, v));
            Plant(root + normal * (thick * 2f), normal - way * 0.15f, new Vec2(u, v));
            Plant(root + side * half, normal + side * 0.75f, new Vec2(u + du, v));
            Plant(middle - side * (half * 0.86f) - normal * (thick * 0.5f), normal - side * 0.75f, new Vec2(u - du * 0.86f, v - dv * 0.5f));
            Plant(middle + normal * thick, normal, new Vec2(u, v - dv * 0.5f));
            Plant(middle + side * (half * 0.86f) - normal * (thick * 0.5f), normal + side * 0.75f, new Vec2(u + du * 0.86f, v - dv * 0.5f));
            Plant(tip, normal + way * 0.45f, new Vec2(MathF.Min(u + 0.03f, SasquatchCoat.FurEnd - 0.004f), v - dv));      // tips are a little lighter

            // Over it, and under it where it stands off
            Triangle(first, first + 1, first + 3);
            Triangle(first + 1, first + 4, first + 3);
            Triangle(first + 1, first + 5, first + 4);
            Triangle(first + 1, first + 2, first + 5);
            Triangle(first + 3, first + 4, first + 6);
            Triangle(first + 4, first + 5, first + 6);
            Triangle(first, first + 5, first + 2);
            Triangle(first, first + 3, first + 5);
            Triangle(first + 3, first + 6, first + 5);
        }

        /// <summary>A point of a sheet between its corners: where it is, the way it faces, the way its rows go, its place on the picture.</summary>
        public void Sample(Sheet sheet, float row, float turn, out Vec3 at, out Vec3 normal, out Vec3 along, out Vec2 uv)
        {
            row = Math.Clamp(row, 0f, sheet.Rows - 1.001f);
            float side = (turn - MathF.Floor(turn)) * sheet.Sides;
            int r = (int)row, s = (int)side % sheet.Sides, t = (s + 1) % sheet.Sides;
            float fr = row - r, fs = side - (int)side;
            int a = sheet.First + r * sheet.Sides + s, b = sheet.First + r * sheet.Sides + t, c = a + sheet.Sides, d = b + sheet.Sides;
            Vec3 low = Vec3.Lerp(Mesh.Vertices[a], Mesh.Vertices[b], fs), high = Vec3.Lerp(Mesh.Vertices[c], Mesh.Vertices[d], fs);
            at = Vec3.Lerp(low, high, fr);
            along = (high - low).Normalized();
            normal = Vec3.Lerp(Vec3.Lerp(Mesh.Normals[a], Mesh.Normals[b], fs), Vec3.Lerp(Mesh.Normals[c], Mesh.Normals[d], fs), fr).Normalized();
            Vec2 ua = Mesh.Uvs[a], ub = Mesh.Uvs[b], uc = Mesh.Uvs[c], ud = Mesh.Uvs[d];
            uv = new Vec2((ua.X * (1f - fs) + ub.X * fs) * (1f - fr) + (uc.X * (1f - fs) + ud.X * fs) * fr,
                (ua.Y * (1f - fs) + ub.Y * fs) * (1f - fr) + (uc.Y * (1f - fs) + ud.Y * fs) * fr);
        }

        #endregion

        private float Next() => _random.Range(0f, 1f);

        private void Add(Vec3 point, Vec2 uv)
        {
            Mesh.Vertices.Add(point);
            Mesh.Uvs.Add(uv);
        }

        private void Plant(Vec3 point, Vec3 normal, Vec2 uv)
        {
            Add(point, uv);
            Mesh.Normals.Add(normal.Normalized());
        }

        private void Triangle(int a, int b, int c)
        {
            Mesh.Triangles.Add(a);
            Mesh.Triangles.Add(b);
            Mesh.Triangles.Add(c);
        }
    }
}
