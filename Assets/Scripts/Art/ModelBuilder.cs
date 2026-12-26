using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>
    /// Builds an ArtModel out of simple faceted solids. Everything is flat shaded unless its paint is
    /// Soft: the low-poly look is the style. Triangles are wound the way Unity expects
    /// (the normal is cross(b - a, c - a)), whatever order a solid was described in.
    /// </summary>
    public sealed class ModelBuilder
    {
        private readonly ArtModel _model;
        private readonly Dictionary<string, ArtPart> _parts = new Dictionary<string, ArtPart>();
        private readonly Stack<float[]> _stack = new Stack<float[]>(), _spare = new Stack<float[]>();
        private ArtPart _part;

        // How the pattern lies on what is drawn next: the solid being drawn, the direction asked for, or no pattern at all
        private ArtGrain _solid, _asked;
        private bool _inSolid, _asks, _plain;

        // The one place in its picture that everything without places of its own shows, while the paint is one with spots
        private Vec2 _spot;
        private bool _spotted;

        // Current transform, row-major 3x4: [0..2 | 3], [4..6 | 7], [8..10 | 11]
        private float[] _m = { 1f, 0f, 0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 1f, 0f };

        private readonly bool _borrows;

        /// <summary>borrows: for a model that is only made into a mesh and then released (ArtPart.Borrow).</summary>
        public ModelBuilder(string name, bool borrows = false)
        {
            _borrows = borrows;
            _model = new ArtModel { Name = name };
        }

        /// <summary>
        /// The model, its Soft paints smoothed. Whoever takes the model first and goes on adding to it
        /// asks for it again at the end if one of its paints is Soft.
        /// </summary>
        public ArtModel Build()
        {
            for (int i = 0; i < _model.Parts.Count; i++)
            {
                ArtPart part = _model.Parts[i];
                if (part.CreaseDegrees > 0f) ArtSmoothing.Apply(part, part.CreaseDegrees);
            }
            return _model;
        }

        /// <summary>Choose the surface the following solids belong to (created on first use).</summary>
        public ModelBuilder Paint(string name, ArtColor color, float smoothness = 0.1f, float metallic = 0f)
        {
            return Paint(name, color, ArtColor.Black, smoothness, metallic);
        }

        public ModelBuilder Paint(string name, ArtColor color, ArtColor emission, float smoothness = 0.1f, float metallic = 0f)
        {
            if (!_parts.TryGetValue(name, out _part))
            {
                _part = new ArtPart { Name = name, Color = color, Emission = emission, Smoothness = smoothness, Metallic = metallic };
                if (_borrows) _part.Borrow();
                _parts[name] = _part;
                _model.Parts.Add(_part);
            }
            _spotted = false;
            return this;
        }

        /// <summary>
        /// Shade the current paint as a round surface: faces that meet at less than creaseDegrees run
        /// into each other, sharper edges stay edges. 0 is flat, as every paint starts.
        /// </summary>
        public ModelBuilder Soft(float creaseDegrees)
        {
            Current().CreaseDegrees = creaseDegrees;
            return this;
        }

        /// <summary>Give the current paint a tiling pattern (its colour is multiplied by it).</summary>
        public ModelBuilder Texture(ArtTexture texture)
        {
            Current().Texture = texture;
            return this;
        }

        /// <summary>Give the current paint one of the sprayed pictures.</summary>
        public ModelBuilder Spray(SprayKind kind)
        {
            Current().Spray = kind;
            return this;
        }

        /// <summary>Colour the current paint out of the needles' picture (NeedleColours).</summary>
        public ModelBuilder Needles()
        {
            Current().Needles = true;
            return this;
        }

        /// <summary>
        /// Until the next Paint, whatever is drawn without places of its own shows this one place of its paint's
        /// picture: a plain colour out of a sheet that holds several.
        /// </summary>
        public ModelBuilder Spot(Vec2 at)
        {
            _spot = at;
            _spotted = true;
            return this;
        }

        /// <summary>
        /// Lay the grain of wood and bark along this direction (in the current space) on the triangles
        /// drawn next, until GrainAsDrawn. Boxes and tubes do not need it: theirs runs their long way.
        /// </summary>
        public ModelBuilder Grain(float x, float y, float z)
        {
            _asked = ArtGrain.Along(ApplyDirection(new Vec3(x, y, z)));
            _asks = true;
            return this;
        }

        /// <summary>Back to the usual: a triangle's pattern is laid by the way it faces.</summary>
        public ModelBuilder GrainAsDrawn()
        {
            _asks = false;
            return this;
        }

        /// <summary>
        /// While on, what is drawn shows none of its paint's pattern, only its colour: for the smooth
        /// things that share a part with patterned ones (a car in a shop front's paint). For the world's
        /// patterns, not the cloths.
        /// </summary>
        public ModelBuilder Plain(bool on)
        {
            _plain = on;
            return this;
        }

        // The part being added to; a solid drawn before any paint gets a plain light grey one
        private ArtPart Current()
        {
            if (_part == null) Paint("default", new ArtColor(0.8f, 0.8f, 0.8f));
            return _part;
        }

        #region Transform

        public ModelBuilder Push()
        {
            float[] kept = _spare.Count > 0 ? _spare.Pop() : new float[12];
            Array.Copy(_m, kept, kept.Length);
            _stack.Push(kept);
            return this;
        }

        public ModelBuilder Pop()
        {
            if (_stack.Count == 0) return this;
            _spare.Push(_m);
            _m = _stack.Pop();
            return this;
        }

        public ModelBuilder Translate(float x, float y, float z)
        {
            _m[3] += _m[0] * x + _m[1] * y + _m[2] * z;
            _m[7] += _m[4] * x + _m[5] * y + _m[6] * z;
            _m[11] += _m[8] * x + _m[9] * y + _m[10] * z;
            return this;
        }

        public ModelBuilder Scale(float x, float y, float z)
        {
            for (int row = 0; row < 3; row++)
            {
                _m[row * 4] *= x;
                _m[row * 4 + 1] *= y;
                _m[row * 4 + 2] *= z;
            }
            return this;
        }

        public ModelBuilder Scale(float s)
        {
            return Scale(s, s, s);
        }

        /// <summary>Degrees, the way Unity turns: positive X pitches forward down, positive Y turns right.</summary>
        public ModelBuilder RotateX(float degrees)
        {
            Rotate(1, 2, degrees);
            return this;
        }

        public ModelBuilder RotateY(float degrees)
        {
            Rotate(2, 0, degrees);
            return this;
        }

        public ModelBuilder RotateZ(float degrees)
        {
            Rotate(0, 1, degrees);
            return this;
        }

        // Multiply by a rotation in the plane of two axes (a toward b)
        private void Rotate(int a, int b, float degrees)
        {
            float radians = degrees * (MathF.PI / 180f);
            float c = MathF.Cos(radians);
            float s = MathF.Sin(radians);
            for (int row = 0; row < 3; row++)
            {
                float va = _m[row * 4 + a];
                float vb = _m[row * 4 + b];
                _m[row * 4 + a] = va * c + vb * s;
                _m[row * 4 + b] = vb * c - va * s;
            }
        }

        private Vec3 Apply(Vec3 p)
        {
            return new Vec3(
                _m[0] * p.X + _m[1] * p.Y + _m[2] * p.Z + _m[3],
                _m[4] * p.X + _m[5] * p.Y + _m[6] * p.Z + _m[7],
                _m[8] * p.X + _m[9] * p.Y + _m[10] * p.Z + _m[11]);
        }

        private Vec3 ApplyDirection(Vec3 d)
        {
            return new Vec3(
                _m[0] * d.X + _m[1] * d.Y + _m[2] * d.Z,
                _m[4] * d.X + _m[5] * d.Y + _m[6] * d.Z,
                _m[8] * d.X + _m[9] * d.Y + _m[10] * d.Z);
        }

        private bool Mirrored
        {
            get
            {
                float determinant =
                    _m[0] * (_m[5] * _m[10] - _m[6] * _m[9])
                    - _m[1] * (_m[4] * _m[10] - _m[6] * _m[8])
                    + _m[2] * (_m[4] * _m[9] - _m[5] * _m[8]);
                return determinant < 0f;
            }
        }

        #endregion

        #region Triangles

        /// <summary>
        /// Add a triangle that faces the way outward points (in the solid's own space, before
        /// the transform). The vertex order given does not matter.
        /// </summary>
        public void Triangle(Vec3 a, Vec3 b, Vec3 c, Vec3 outward)
        {
            AddTriangle(a, b, c, Vec3.Dot(Vec3.Cross(b - a, c - a), outward) < 0f, false, default, default, default);
        }

        /// <summary>
        /// Add a triangle with a place in a picture at each corner. Its order counts: it faces the way
        /// cross(b - a, c - a) points (under a mirroring transform too). Give a paint UVs on all of its
        /// triangles or on none; the ones left out would all show the picture's corner.
        /// </summary>
        public void Triangle(Vec3 a, Vec3 b, Vec3 c, Vec2 ua, Vec2 ub, Vec2 uc)
        {
            AddTriangle(a, b, c, false, true, ua, ub, uc);
        }

        /// <summary>The same facing the way outward points, whatever the order.</summary>
        public void Triangle(Vec3 a, Vec3 b, Vec3 c, Vec3 outward, Vec2 ua, Vec2 ub, Vec2 uc)
        {
            AddTriangle(a, b, c, Vec3.Dot(Vec3.Cross(b - a, c - a), outward) < 0f, true, ua, ub, uc);
        }

        private void AddTriangle(Vec3 a, Vec3 b, Vec3 c, bool flip, bool mapped, Vec2 ua, Vec2 ub, Vec2 uc)
        {
            ArtPart part = Current();
            if (Vec3.Cross(b - a, c - a).Length < 1e-10f) return;     // degenerate: nothing to draw

            if (Mirrored) flip = !flip;
            if (flip)
            {
                (b, c) = (c, b);
                (ub, uc) = (uc, ub);
            }

            Vec3 ta = Apply(a);
            Vec3 tb = Apply(b);
            Vec3 tc = Apply(c);
            Vec3 normal = Vec3.Cross(tb - ta, tc - ta);
            if (normal.Length < 1e-10f) return;
            normal = normal.Normalized();

            // A pattern of the world is laid here, while it is known what is being drawn
            if (!mapped && ArtTextureArt.IsWorld(part.Texture))
            {
                Lay(part.Texture, ta, tb, tc, normal, out ua, out ub, out uc);
                mapped = true;
            }
            else if (mapped && _plain && ArtTextureArt.IsWorld(part.Texture))
            {
                ua = ub = uc = ArtTextureArt.PlainSpot(part.Texture);
            }

            if (!mapped && _spotted)
            {
                ua = ub = uc = _spot;
                mapped = true;
            }

            if (mapped || part.Uvs.Count > 0)
            {
                while (part.Uvs.Count < part.Vertices.Count) part.Uvs.Add(default);
                part.Uvs.Add(ua);
                part.Uvs.Add(ub);
                part.Uvs.Add(uc);
            }
            part.Vertices.Add(ta);
            part.Vertices.Add(tb);
            part.Vertices.Add(tc);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
            part.Normals.Add(normal);
        }

        private void Lay(ArtTexture kind, Vec3 a, Vec3 b, Vec3 c, Vec3 normal, out Vec2 ua, out Vec2 ub, out Vec2 uc)
        {
            if (_plain)
            {
                ua = ub = uc = ArtTextureArt.PlainSpot(kind);
            }
            else if ((_inSolid || _asks) && ArtGrain.Runs(kind))
            {
                ArtGrain grain = _inSolid ? _solid : _asked;
                ua = grain.At(a, normal, kind);
                ub = grain.At(b, normal, kind);
                uc = grain.At(c, normal, kind);
            }
            else
            {
                ArtProjection.Triangle(kind, a, b, c, ArtTextureArt.Metres(kind), out ua, out ub, out uc);
            }
        }

        // The grain of a box of this size around (0, y, 0) runs its long way
        private void BeginSolid(float width, float height, float depth, float y)
        {
            if (_part == null || !ArtGrain.Runs(_part.Texture)) return;

            Vec3 x = ApplyDirection(new Vec3(width * 0.5f, 0f, 0f));
            Vec3 up = ApplyDirection(new Vec3(0f, height * 0.5f, 0f));
            Vec3 z = ApplyDirection(new Vec3(0f, 0f, depth * 0.5f));
            float lx = x.Length, ly = up.Length, lz = z.Length;
            Vec3 middle = Apply(new Vec3(0f, y, 0f));
            if (ly > lx && ly > lz) _solid = ArtGrain.Of(middle, up, x, z);
            else if (lz > lx) _solid = ArtGrain.Of(middle, z, x, up);
            else _solid = ArtGrain.Of(middle, x, up, z);
            _inSolid = true;
        }

        private void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 outward)
        {
            Triangle(a, b, c, outward);
            Triangle(a, c, d, outward);
        }

        #endregion

        #region Solids

        /// <summary>
        /// A tapered tube between two points: a trunk, a branch, a pole, and with one radius zero
        /// a cone. Ends are closed unless a cap is switched off.
        /// </summary>
        public ModelBuilder Tube(Vec3 from, Vec3 to, float fromRadius, float toRadius, int sides,
            bool capFrom = true, bool capTo = true, float twistDegrees = 0f)
        {
            if (sides < 3) sides = 3;
            Vec3 axis = to - from;
            if (axis.Length < 1e-6f) return this;
            Vec3 forward = axis.Normalized();

            // Any two directions square to the axis
            Vec3 helper = MathF.Abs(forward.Y) < 0.95f ? Vec3.Up : new Vec3(1f, 0f, 0f);
            Vec3 u = Vec3.Cross(helper, forward).Normalized();
            Vec3 v = Vec3.Cross(forward, u);

            // Grain runs the tube's length and goes round its thicker end, side by side
            ArtTexture kind = _part != null ? _part.Texture : ArtTexture.None;
            bool grained = ArtGrain.Runs(kind) && !_plain;
            float thick = MathF.Max(fromRadius, toRadius), done = 0f, scale = 1f, begin = 0f, end = 0f;
            if (grained)
            {
                float around = 0f;
                for (int i = 0; i < sides; i++) around += Side(u, v, i, sides, thick);
                Vec3 laid = ApplyDirection(axis);
                ArtGrain.Round(kind, Apply(from), laid.Normalized(), around, out begin, out scale);
                end = begin + laid.Length / ArtTextureArt.Metres(kind);
            }

            float twist = twistDegrees * (MathF.PI / 180f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = MathF.PI * 2f * i / sides;
                float a1 = MathF.PI * 2f * (i + 1) / sides;
                Vec3 d0 = u * MathF.Cos(a0) + v * MathF.Sin(a0);
                Vec3 d1 = u * MathF.Cos(a1) + v * MathF.Sin(a1);
                Vec3 e0 = u * MathF.Cos(a0 + twist) + v * MathF.Sin(a0 + twist);
                Vec3 e1 = u * MathF.Cos(a1 + twist) + v * MathF.Sin(a1 + twist);

                Vec3 b0 = from + d0 * fromRadius;
                Vec3 b1 = from + d1 * fromRadius;
                Vec3 t0 = to + e0 * toRadius;
                Vec3 t1 = to + e1 * toRadius;
                Vec3 outward = d0 + d1;

                if (grained)
                {
                    float r0 = done * scale;
                    done += Side(u, v, i, sides, thick);
                    float r1 = done * scale;
                    Vec2 ub0 = ArtGrain.Lay(kind, begin, r0), ub1 = ArtGrain.Lay(kind, begin, r1);
                    Vec2 ut0 = ArtGrain.Lay(kind, end, r0), ut1 = ArtGrain.Lay(kind, end, r1);
                    if (toRadius > 0f) Triangle(b0, t0, t1, outward, ub0, ut0, ut1);
                    if (fromRadius > 0f) Triangle(b0, t1, b1, outward, ub0, ut1, ub1);
                }
                else
                {
                    if (toRadius > 0f) Triangle(b0, t0, t1, outward);
                    if (fromRadius > 0f) Triangle(b0, t1, b1, outward);
                }

                if (capFrom && fromRadius > 0f) Triangle(from, b0, b1, forward * -1f);
                if (capTo && toRadius > 0f) Triangle(to, t0, t1, forward);
            }
            return this;
        }

        // How wide side i of a tube is once it is in place
        private float Side(Vec3 u, Vec3 v, int i, int sides, float radius)
        {
            float a0 = MathF.PI * 2f * i / sides, a1 = MathF.PI * 2f * (i + 1) / sides;
            return ApplyDirection((u * (MathF.Cos(a1) - MathF.Cos(a0)) + v * (MathF.Sin(a1) - MathF.Sin(a0))) * radius).Length;
        }

        /// <summary>A cone or frustum standing on y = 0.</summary>
        public ModelBuilder Cone(float baseRadius, float topRadius, float height, int sides,
            bool capBase = true, bool capTop = true, float twistDegrees = 0f)
        {
            return Tube(Vec3.Zero, new Vec3(0f, height, 0f), baseRadius, topRadius, sides, capBase, capTop, twistDegrees);
        }

        /// <summary>A box centred on the origin.</summary>
        public ModelBuilder Box(float width, float height, float depth)
        {
            float x = width * 0.5f, y = height * 0.5f, z = depth * 0.5f;
            Vec3 p000 = new Vec3(-x, -y, -z), p100 = new Vec3(x, -y, -z), p010 = new Vec3(-x, y, -z), p110 = new Vec3(x, y, -z);
            Vec3 p001 = new Vec3(-x, -y, z), p101 = new Vec3(x, -y, z), p011 = new Vec3(-x, y, z), p111 = new Vec3(x, y, z);

            BeginSolid(width, height, depth, 0f);
            Quad(p000, p010, p110, p100, new Vec3(0f, 0f, -1f));
            Quad(p001, p101, p111, p011, new Vec3(0f, 0f, 1f));
            Quad(p000, p001, p011, p010, new Vec3(-1f, 0f, 0f));
            Quad(p100, p110, p111, p101, new Vec3(1f, 0f, 0f));
            Quad(p010, p011, p111, p110, new Vec3(0f, 1f, 0f));
            Quad(p000, p100, p101, p001, new Vec3(0f, -1f, 0f));
            _inSolid = false;
            return this;
        }

        /// <summary>A box centred on the origin without its top and bottom, where nobody ever sees them.</summary>
        public ModelBuilder Sleeve(float width, float height, float depth)
        {
            float x = width * 0.5f, y = height * 0.5f, z = depth * 0.5f;
            Vec3 p000 = new Vec3(-x, -y, -z), p100 = new Vec3(x, -y, -z), p010 = new Vec3(-x, y, -z), p110 = new Vec3(x, y, -z);
            Vec3 p001 = new Vec3(-x, -y, z), p101 = new Vec3(x, -y, z), p011 = new Vec3(-x, y, z), p111 = new Vec3(x, y, z);

            BeginSolid(width, height, depth, 0f);
            Quad(p000, p010, p110, p100, new Vec3(0f, 0f, -1f));
            Quad(p001, p101, p111, p011, new Vec3(0f, 0f, 1f));
            Quad(p000, p001, p011, p010, new Vec3(-1f, 0f, 0f));
            Quad(p100, p110, p111, p101, new Vec3(1f, 0f, 0f));
            _inSolid = false;
            return this;
        }

        /// <summary>
        /// A box whose top face is smaller than its base (a wedge, a plinth, a snow cap on a
        /// post), standing on y = 0.
        /// </summary>
        public ModelBuilder TaperedBox(float width, float depth, float height, float topWidth, float topDepth)
        {
            float x = width * 0.5f, z = depth * 0.5f, tx = topWidth * 0.5f, tz = topDepth * 0.5f;
            Vec3 b00 = new Vec3(-x, 0f, -z), b10 = new Vec3(x, 0f, -z), b01 = new Vec3(-x, 0f, z), b11 = new Vec3(x, 0f, z);
            Vec3 t00 = new Vec3(-tx, height, -tz), t10 = new Vec3(tx, height, -tz), t01 = new Vec3(-tx, height, tz), t11 = new Vec3(tx, height, tz);

            BeginSolid(MathF.Max(width, topWidth), height, MathF.Max(depth, topDepth), height * 0.5f);
            Quad(b00, t00, t10, b10, new Vec3(0f, 0f, -1f));
            Quad(b01, b11, t11, t01, new Vec3(0f, 0f, 1f));
            Quad(b00, b01, t01, t00, new Vec3(-1f, 0f, 0f));
            Quad(b10, t10, t11, b11, new Vec3(1f, 0f, 0f));
            Quad(t00, t01, t11, t10, new Vec3(0f, 1f, 0f));
            Quad(b00, b10, b11, b01, new Vec3(0f, -1f, 0f));
            _inSolid = false;
            return this;
        }

        /// <summary>
        /// A faceted ball centred on the origin. With roughness it becomes a boulder or a clump:
        /// every corner is pushed in or out by up to that fraction of the radius.
        /// </summary>
        public ModelBuilder Ball(float radius, int detail, float roughness = 0f, int seed = 0)
        {
            // Icosahedron
            float t = (1f + MathF.Sqrt(5f)) * 0.5f;
            var corners = new List<Vec3>
            {
                new Vec3(-1f, t, 0f), new Vec3(1f, t, 0f), new Vec3(-1f, -t, 0f), new Vec3(1f, -t, 0f),
                new Vec3(0f, -1f, t), new Vec3(0f, 1f, t), new Vec3(0f, -1f, -t), new Vec3(0f, 1f, -t),
                new Vec3(t, 0f, -1f), new Vec3(t, 0f, 1f), new Vec3(-t, 0f, -1f), new Vec3(-t, 0f, 1f)
            };
            var faces = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int i = 0; i < corners.Count; i++) corners[i] = corners[i].Normalized();

            if (detail > 3) detail = 3;
            for (int level = 0; level < detail; level++)
            {
                var midpoints = new Dictionary<long, int>();
                var next = new List<int>(faces.Count * 4);
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    int ab = Midpoint(corners, midpoints, a, b);
                    int bc = Midpoint(corners, midpoints, b, c);
                    int ca = Midpoint(corners, midpoints, c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = next;
            }

            var points = new Vec3[corners.Count];
            var random = new ArtRandom(seed * 7919 + 13);
            for (int i = 0; i < corners.Count; i++)
            {
                float push = roughness > 0f ? 1f + random.Range(-roughness, roughness) : 1f;
                points[i] = corners[i] * (radius * push);
            }

            for (int i = 0; i < faces.Count; i += 3)
            {
                Vec3 a = points[faces[i]], b = points[faces[i + 1]], c = points[faces[i + 2]];
                Triangle(a, b, c, a + b + c);
            }
            return this;
        }

        private static int Midpoint(List<Vec3> corners, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index)) return index;

            corners.Add(((corners[a] + corners[b]) * 0.5f).Normalized());
            index = corners.Count - 1;
            cache[key] = index;
            return index;
        }

        #endregion
    }
}
