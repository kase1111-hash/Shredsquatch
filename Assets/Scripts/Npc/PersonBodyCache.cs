using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;

namespace Shredsquatch.Npc
{
    /// <summary>
    /// The bodies of the people in the town and the lodge, one draw each: a skinned mesh a shape with a
    /// single submesh, whose every triangle points at its colour's place in one small palette texture, and a
    /// material a look that points at the look's row of it. Built on first use and kept until the director that
    /// owns the cache is destroyed; the meshes stay readable so WebGL can skin them on the CPU.
    /// </summary>
    public sealed class PersonBodyCache
    {
        /// <summary>The palette: a column a colour, a row a look, with room to spare in both.</summary>
        public const int PaletteWidth = 16, PaletteHeight = 32;

        private readonly Mesh[] _meshes = new Mesh[PersonLooks.ShapeCount];
        private readonly Material[] _materials = new Material[PersonLooks.Count];
        private Texture2D _palette;

        /// <summary>The body for a look; template is any URP/Lit material to copy (null: the shader by name).</summary>
        public bool TryGet(int look, Material template, out Mesh mesh, out Material material)
        {
            if (look < 0 || look >= PersonLooks.Count) look = 0;
            int shape = (int)PersonLooks.Get(look).Shape;
            if (_meshes[shape] == null) _meshes[shape] = BuildMesh((PersonShape)shape);
            if (_materials[look] == null) _materials[look] = BuildMaterial(look, template);

            mesh = _meshes[shape];
            material = _materials[look];
            return mesh != null && material != null;
        }

        /// <summary>One shape's mesh made ahead of its first use.</summary>
        public void Warm(int shape)
        {
            if (shape >= 0 && shape < _meshes.Length && _meshes[shape] == null) _meshes[shape] = BuildMesh((PersonShape)shape);
        }

        /// <summary>Destroy everything this cache made.</summary>
        public void Clear()
        {
            for (int i = 0; i < _meshes.Length; i++) Drop(ref _meshes[i]);
            for (int i = 0; i < _materials.Length; i++) Drop(ref _materials[i]);
            Drop(ref _palette);
        }

        private static void Drop<T>(ref T made) where T : Object
        {
            // Outside play (an editor test) it can only be destroyed at once
            if (made != null)
            {
                if (Application.isPlaying) Object.Destroy(made);
                else Object.DestroyImmediate(made);
            }
            made = null;
        }

        private static Mesh BuildMesh(PersonShape shape)
        {
            ArtModel[] bones = NpcArt.BuildPerson(shape);
            int count = 0;
            for (int bone = 0; bone < bones.Length; bone++) count += bones[bone].TriangleCount * 3;
            if (count == 0) return null;

            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var weights = new BoneWeight[count];
            var indices = new int[count];
            int next = 0;
            for (int bone = 0; bone < bones.Length; bone++)
            {
                List<ArtPart> parts = bones[bone].Parts;
                for (int p = 0; p < parts.Count; p++)
                {
                    ArtPart part = parts[p];
                    var uv = new Vector2((ToneOf(part.Name) + 0.5f) / PaletteWidth, 0.5f / PaletteHeight);
                    for (int v = 0; v < part.Vertices.Count; v++)
                    {
                        Vec3 position = part.Vertices[v], normal = part.Normals[v];
                        vertices[next] = new Vector3(position.X, position.Y, position.Z);
                        normals[next] = new Vector3(normal.X, normal.Y, normal.Z);
                        uvs[next] = uv;
                        weights[next] = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
                        indices[next] = next;
                        next++;
                    }
                }
            }

            var bindposes = new Matrix4x4[NpcRig.BoneCount];
            for (int i = 0; i < bindposes.Length; i++) bindposes[i] = Matrix4x4.identity;

            var mesh = new Mesh { name = "Person " + shape };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.SetTriangles(indices, 0, false);
            mesh.bounds = NpcRider.BodyBounds;
            return mesh;
        }

        /// <summary>The palette column of a part, by its name (PersonTone).</summary>
        public static int ToneOf(string part)
        {
            for (int i = 0; i < ToneNames.Length; i++)
            {
                if (ToneNames[i] == part) return i;
            }
            return 0;
        }

        private static readonly string[] ToneNames = System.Enum.GetNames(typeof(PersonTone));

        private Material BuildMaterial(int look, Material template)
        {
            if (_palette == null) _palette = BuildPalette();
            Material material = ProceduralRig.CreateMaterial(template, Color.white);
            material.name = "Person " + look;
            ArtMeshFactory.SetTexture(material, _palette);
            material.SetTextureOffset(material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", new Vector2(0f, (float)look / PaletteHeight));
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", NpcArt.PersonSmoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            material.DisableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", Color.black);
            return material;
        }

        private static Texture2D BuildPalette()
        {
            var pixels = new Color32[PaletteWidth * PaletteHeight];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            for (int look = 0; look < PersonLooks.Count; look++)
            {
                for (int tone = 0; tone < PersonLooks.ToneCount; tone++)
                {
                    ArtColor c = PersonLooks.Get(look).Tone((PersonTone)tone);
                    pixels[look * PaletteWidth + tone] = new Color(c.R, c.G, c.B);
                }
            }

            // Flat squares of colour: no blending between them, near or far
            var texture = new Texture2D(PaletteWidth, PaletteHeight, TextureFormat.RGBA32, false, false)
            {
                name = "People palette",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
