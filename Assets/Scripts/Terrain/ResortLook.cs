using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Terrain
{
    /// <summary>
    /// What all of the resort is drawn with: one material with one picture (ResortSheet) and what shines in it, and the
    /// meshes of the blocks, which blocks that look alike share. A block's mesh goes when the last block with it goes; the material
    /// is kept. The resort is ridden at dusk, so its lamps come on sooner than Hollypine's (ResortArt.GlowAt).
    /// </summary>
    public static class ResortLook
    {
        // How often the picture is halved for things far off: further, and two windows would run into one another
        private const int Mips = 4;

        private sealed class Block
        {
            public Mesh Mesh;
            public int Users;
        }

        private static readonly Dictionary<ResortArt.Style, Block> _blocks = new Dictionary<ResortArt.Style, Block>();
        private static ResortArt.BlockBuild _build;
        private static Material _material;
        private static Texture2D _colors, _lights;
        private static float _glow = 1f;

        /// <summary>How many different block meshes there are now (for tests).</summary>
        public static int BlockMeshes => _blocks.Count;

        /// <summary>The level SetGlow was last given.</summary>
        public static float Glow => _glow;

        /// <summary>The one material; template is the terrain's plain one.</summary>
        public static Material GetMaterial(Material template)
        {
            if (_material != null) return _material;

            if (_colors == null || _lights == null)
            {
                ResortSheet.Paint(out ArtColor[] colors, out ArtColor[] glow);
                _colors = Picture("Resort colours", colors, false);
                // Linear: a material's emission colour is taken as it is written, and so is this
                _lights = Picture("Resort lights", glow, true);
            }

            _material = ProceduralRig.CreateMaterial(template, Color.white);
            _material.name = "Resort";
            ArtMeshFactory.SetTexture(_material, _colors);
            if (_material.HasProperty("_EmissionMap")) _material.SetTexture("_EmissionMap", _lights);
            if (_material.HasProperty("_Smoothness")) _material.SetFloat("_Smoothness", ResortSheet.Smoothness);
            if (_material.HasProperty("_Metallic")) _material.SetFloat("_Metallic", 0f);
            ProceduralRig.SetEmission(_material, Color.white * _glow);
            return _material;
        }

        /// <summary>Sets how brightly windows, lamps and water shine, 0 to 1.</summary>
        public static void SetGlow(float glow)
        {
            glow = Mathf.Clamp01(glow);
            if (Mathf.Approximately(glow, _glow)) return;
            _glow = glow;
            if (_material != null) ProceduralRig.SetEmission(_material, Color.white * glow);
        }

        /// <summary>
        /// Is there a block standing whose mesh this one can share, or is its own drawn up? If not, that goes on a step: call it on the next
        /// frame again, until Take costs little.
        /// </summary>
        public static bool Ready(in ResortArt.Style style)
        {
            if (_blocks.TryGetValue(style, out Block block) && block.Mesh != null) return true;
            if (_build == null || !_build.Style.Equals(style)) _build = new ResortArt.BlockBuild(style);
            if (_build.Done) return true;
            _build.Step();
            return false;
        }

        /// <summary>A block's mesh, built if no block standing has it. Give it back with Release.</summary>
        public static Mesh Take(in ResortArt.Style style)
        {
            if (!_blocks.TryGetValue(style, out Block block) || block.Mesh == null)
            {
                bool drawn = _build != null && _build.Done && _build.Style.Equals(style);
                block = new Block { Mesh = BuildMesh(drawn ? _build.Model : ResortArt.BuildBlock(style)) };
                _build = null;
                _blocks[style] = block;
            }
            block.Users++;
            return block.Mesh;
        }

        public static void Release(in ResortArt.Style style)
        {
            if (!_blocks.TryGetValue(style, out Block block) || --block.Users > 0) return;
            _blocks.Remove(style);
            if (block.Mesh != null) Object.Destroy(block.Mesh);
        }

        /// <summary>
        /// A resort model as one mesh: all of it is on the one picture (ResortSheet.Fold). The two halves of a flat piece
        /// follow each other and share two of their corners, which are kept once. Null for an empty model.
        /// </summary>
        public static Mesh BuildMesh(ArtModel model)
        {
            ArtPart part = null;
            for (int i = 0; i < model.Parts.Count; i++)
            {
                if (model.Parts[i].Name == ResortSheet.SheetPart) part = model.Parts[i];
            }
            if (part == null || part.Vertices.Count == 0) return null;

            int count = part.Vertices.Count;
            _vertices.Clear();
            _normals.Clear();
            _uvs.Clear();
            _triangles.Clear();
            for (int i = 0; i < count; i += 3)
            {
                bool second = i + 5 < count && Same(part, i, i + 3) && Same(part, i + 2, i + 4);
                int first = _vertices.Count;
                for (int c = 0; c < 3; c++)
                {
                    Add(part, i + c);
                    _triangles.Add(first + c);
                }
                if (!second) continue;
                Add(part, i + 5);
                _triangles.Add(first);
                _triangles.Add(first + 2);
                _triangles.Add(first + 3);
                i += 3;
            }

            var mesh = new Mesh { name = model.Name };
            if (_vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static readonly List<Vector3> _vertices = new List<Vector3>(), _normals = new List<Vector3>();
        private static readonly List<Vector2> _uvs = new List<Vector2>();
        private static readonly List<int> _triangles = new List<int>();

        private static bool Same(ArtPart p, int a, int b)
        {
            Vec3 v = p.Vertices[a], w = p.Vertices[b], n = p.Normals[a], m = p.Normals[b];
            Vec2 s = p.Uvs[a], t = p.Uvs[b];
            return v.X == w.X && v.Y == w.Y && v.Z == w.Z && s.X == t.X && s.Y == t.Y && Vec3.Dot(n, m) > 0.9999f;
        }

        private static void Add(ArtPart p, int i)
        {
            Vec3 v = p.Vertices[i], n = p.Normals[i];
            _vertices.Add(new Vector3(v.X, v.Y, v.Z));
            _normals.Add(new Vector3(n.X, n.Y, n.Z));
            _uvs.Add(new Vector2(p.Uvs[i].X, p.Uvs[i].Y));
        }

        private static Texture2D Picture(string name, ArtColor[] colors, bool linear)
        {
            var pixels = new Color32[colors.Length];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color(colors[i].R, colors[i].G, colors[i].B);
            var texture = new Texture2D(ResortSheet.Width, ResortSheet.Height, TextureFormat.RGBA32, Mips, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Point
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // With domain reload off in the editor, statics outlive the objects they point at
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _blocks.Clear();
            _build = null;
            _material = null;
            _colors = _lights = null;
            _glow = 1f;
        }
    }
}
