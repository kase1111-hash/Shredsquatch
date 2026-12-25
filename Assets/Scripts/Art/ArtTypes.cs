using System;
using System.Collections.Generic;

namespace Shredsquatch.Art
{
    /// <summary>A point of a texture: (0, 0) its bottom left, (1, 1) its top right; past them it repeats.</summary>
    public struct Vec2
    {
        public float X, Y;

        public Vec2(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// The small tiling patterns a part can wear (ArtTextureArt draws them). Each is a shade of grey
    /// that the part's own colour is multiplied by, so one knit does for every hat.
    /// </summary>
    public enum ArtTexture
    {
        None = 0,
        Knit = 1,
        Rib = 2,
        Fleece = 3,
        Weave = 4,
        Wood = 5,
        Bark = 6,
        Rock = 7,
        Brick = 8,
        Shingle = 9,
        Asphalt = 10
    }

    /// <summary>A point or direction in a model's own space (metres, Y up, +Z forward).</summary>
    public struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public static readonly Vec3 Zero = new Vec3(0f, 0f, 0f);
        public static readonly Vec3 Up = new Vec3(0f, 1f, 0f);

        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Vec3 operator *(Vec3 a, float k) => new Vec3(a.X * k, a.Y * k, a.Z * k);

        public float Length => MathF.Sqrt(X * X + Y * Y + Z * Z);

        public Vec3 Normalized()
        {
            float length = Length;
            return length > 1e-9f ? new Vec3(X / length, Y / length, Z / length) : Up;
        }

        public static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }

        public static Vec3 Lerp(Vec3 a, Vec3 b, float t) => a + (b - a) * t;
    }

    /// <summary>An RGB colour in 0-1 components, as UnityEngine.Color takes them.</summary>
    public struct ArtColor
    {
        public float R, G, B;

        public ArtColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static readonly ArtColor Black = new ArtColor(0f, 0f, 0f);

        public bool IsBlack => R <= 0f && G <= 0f && B <= 0f;

        public ArtColor Scaled(float k) => new ArtColor(R * k, G * k, B * k);

        public static ArtColor Lerp(ArtColor a, ArtColor b, float t)
        {
            return new ArtColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }
    }

    /// <summary>Small seeded generator, so a model is the same every time it is built.</summary>
    public struct ArtRandom
    {
        private uint _state;

        public ArtRandom(int seed)
        {
            _state = unchecked((uint)seed * 2654435761u) | 1u;
        }

        /// <summary>0 (inclusive) to 1 (exclusive).</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) * (1f / 16777216f);
        }

        public float Range(float min, float max) => min + (max - min) * Next();

        public int Range(int min, int maxExclusive)
        {
            int span = maxExclusive - min;
            return span <= 0 ? min : min + (int)(Next() * span) % span;
        }
    }

    /// <summary>
    /// The triangles of a model that share one surface: one mesh and one material in the game.
    /// Every triangle has its own three vertices. They share its normal, unless the part is smoothed
    /// (CreaseDegrees): the low-poly look is flat shaded.
    /// </summary>
    public sealed class ArtPart
    {
        public string Name;
        public ArtColor Color;
        public ArtColor Emission;
        public float Smoothness;
        public float Metallic;

        /// <summary>The pattern Color is seen through. A mesh made by ArtMeshFactory gets the UVs for it.</summary>
        public ArtTexture Texture;

        /// <summary>The sprayed picture it wears instead (SprayPaint, SprayBoards); its triangles bring their places in it. ArtMeshFactory gives it the material.</summary>
        public SprayKind Spray;

        /// <summary>It is needles: drawn with NeedleColours' picture, in which every vertex has its place. Color is what they are where there is no picture.</summary>
        public bool Needles;

        /// <summary>Faces that meet at a smaller angle than this are shaded as one round surface; 0 leaves every face flat.</summary>
        public float CreaseDegrees;

        public List<Vec3> Vertices { get; private set; } = new List<Vec3>();
        public List<Vec3> Normals { get; private set; } = new List<Vec3>();

        /// <summary>Empty, or one a vertex. Left empty, a part with a Texture is projected from its shape (ArtProjection).</summary>
        public List<Vec2> Uvs { get; private set; } = new List<Vec2>();

        private bool _borrowed;

        public int TriangleCount => Vertices.Count / 3;

        /// <summary>
        /// Draw this still empty part into lists that are used over and over (ArtLists), for a model that is only
        /// made into a mesh: its maker calls ArtModel.Release once it is one.
        /// </summary>
        public ArtPart Borrow()
        {
            if (_borrowed || Vertices.Count > 0) return this;

            _borrowed = true;
            Vertices = ArtLists<Vec3>.Take();
            Normals = ArtLists<Vec3>.Take();
            Uvs = ArtLists<Vec2>.Take();
            return this;
        }

        /// <summary>Give the borrowed lists back: the part is empty afterwards. Does nothing to a part that has its own.</summary>
        public void Release()
        {
            if (!_borrowed) return;

            _borrowed = false;
            ArtLists<Vec3>.Give(Vertices);
            ArtLists<Vec3>.Give(Normals);
            ArtLists<Vec2>.Give(Uvs);
            Vertices = new List<Vec3>();
            Normals = new List<Vec3>();
            Uvs = new List<Vec2>();
        }

        /// <summary>An empty part with everything of this one but its triangles: what a copy starts from.</summary>
        public ArtPart CopyFinish()
        {
            return new ArtPart
            {
                Name = Name,
                Color = Color,
                Emission = Emission,
                Smoothness = Smoothness,
                Metallic = Metallic,
                Texture = Texture,
                Spray = Spray,
                Needles = Needles,
                CreaseDegrees = CreaseDegrees
            };
        }

        /// <summary>
        /// Take the UVs of count vertices of another part, just before those vertices themselves are
        /// added to this one. Costs nothing while neither part has any; where only one has, the
        /// other's vertices get zeros, so there is still one a vertex.
        /// </summary>
        public void CarryUvs(ArtPart from, int first, int count)
        {
            bool given = from.Uvs.Count > 0;
            if (!given && Uvs.Count == 0) return;

            while (Uvs.Count < Vertices.Count) Uvs.Add(default);
            for (int i = 0; i < count; i++)
            {
                Uvs.Add(given && first + i < from.Uvs.Count ? from.Uvs[first + i] : default);
            }
        }
    }

    /// <summary>A model as plain data: nothing here needs the engine, so it can be built, tested and drawn anywhere.</summary>
    public sealed class ArtModel
    {
        public string Name;
        public readonly List<ArtPart> Parts = new List<ArtPart>();

        public int TriangleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Parts.Count; i++) count += Parts[i].TriangleCount;
                return count;
            }
        }

        /// <summary>Give back the lists its parts borrowed (ArtPart.Borrow), which are empty from then on. The others stay as they are.</summary>
        public void Release()
        {
            for (int i = 0; i < Parts.Count; i++) Parts[i].Release();
        }

        /// <summary>The box the model fits in. False when it has no triangles.</summary>
        public bool Bounds(out Vec3 min, out Vec3 max)
        {
            min = new Vec3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new Vec3(float.MinValue, float.MinValue, float.MinValue);
            bool any = false;

            for (int p = 0; p < Parts.Count; p++)
            {
                List<Vec3> vertices = Parts[p].Vertices;
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vec3 v = vertices[i];
                    if (v.X < min.X) min.X = v.X;
                    if (v.Y < min.Y) min.Y = v.Y;
                    if (v.Z < min.Z) min.Z = v.Z;
                    if (v.X > max.X) max.X = v.X;
                    if (v.Y > max.Y) max.Y = v.Y;
                    if (v.Z > max.Z) max.Z = v.Z;
                    any = true;
                }
            }

            if (!any) min = max = Vec3.Zero;
            return any;
        }
    }
}
