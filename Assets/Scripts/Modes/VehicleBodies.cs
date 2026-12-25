using System.Collections.Generic;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Modes
{
    /// <summary>
    /// The traffic's bodies, one draw each: a mesh a look (a car's shape and paint, or the plow), whose every
    /// triangle points at its colour's square in one small picture (CarPalette), and one material a state of
    /// the lights for all of them, so that braking and a plow's beacons are a change of material. The lights
    /// dim by day with the town's (TownBuilder.SetGlow). Built on first use and kept until Clear.
    /// </summary>
    public sealed class VehicleBodies
    {
        public const int Looks = CarArt.Shapes * CarArt.Paints + 1;
        public const int PlowLook = Looks - 1;

        private readonly Mesh[] _meshes = new Mesh[Looks];
        private readonly Material[] _materials = new Material[CarPalette.Rows];
        private Texture2D _colors, _lights;

        public static int LookOf(in TownVehicle v)
        {
            if (v.Kind == VehicleKind.Plow) return PlowLook;
            return CarArt.ShapeOf(v.Kind, v.Look) * CarArt.Paints + Mathf.Clamp(v.Paint, 0, CarArt.Paints - 1);
        }

        /// <summary>The shape a look is ridden over as (CarDeck).</summary>
        public static int DeckOf(int look) => look == PlowLook ? CarDeck.Plow : look / CarArt.Paints;

        public Mesh MeshOf(int look)
        {
            if (_meshes[look] == null) _meshes[look] = BuildMesh(look);
            return _meshes[look];
        }

        /// <summary>The material for a row of CarPalette; template is any URP/Lit material to copy (null: the shader by name).</summary>
        public Material MaterialOf(int row, Material template)
        {
            if (_materials[row] == null) _materials[row] = BuildMaterial(row, template);
            return _materials[row];
        }

        /// <summary>Destroys everything this has made.</summary>
        public void Clear()
        {
            for (int i = 0; i < _meshes.Length; i++) Drop(ref _meshes[i]);
            for (int i = 0; i < _materials.Length; i++) Drop(ref _materials[i]);
            Drop(ref _colors);
            Drop(ref _lights);
        }

        private static void Drop<T>(ref T made) where T : Object
        {
            if (made != null) Object.Destroy(made);
            made = null;
        }

        private static Mesh BuildMesh(int look)
        {
            int shape = look / CarArt.Paints;
            ArtModel model = look == PlowLook
                ? CarArt.Build(VehicleKind.Plow, 0, 0)
                : CarArt.Build(shape == 2 ? VehicleKind.Van : VehicleKind.Car, shape, look % CarArt.Paints);

            int count = model.TriangleCount * 3, next = 0;
            var vertices = new Vector3[count];
            var normals = new Vector3[count];
            var uvs = new Vector2[count];
            var triangles = new int[count];
            for (int p = 0; p < model.Parts.Count; p++)
            {
                ArtPart part = model.Parts[p];
                var uv = new Vector2((Mathf.Max(0, CarPalette.ColumnOf(part.Name)) + 0.5f) / CarPalette.Width, 0.5f / CarPalette.Height);
                for (int v = 0; v < part.Vertices.Count; v++)
                {
                    Vec3 at = part.Vertices[v], normal = part.Normals[v];
                    vertices[next] = new Vector3(at.X, at.Y, at.Z);
                    normals[next] = new Vector3(normal.X, normal.Y, normal.Z);
                    uvs[next] = uv;
                    triangles[next] = next;
                    next++;
                }
            }

            var mesh = new Mesh { name = model.Name };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        private Material BuildMaterial(int row, Material template)
        {
            if (_colors == null)
            {
                _colors = BuildPicture("Vehicle colours", CarPalette.Color, false);
                // Linear: a material's emission colour is taken as it is written, and so is this
                _lights = BuildPicture("Vehicle lights", CarPalette.Emission, true);
            }

            Material material = ProceduralRig.CreateMaterial(template, Color.white);
            material.name = "Vehicle " + row;
            // The lights' picture follows the colours' offset in the shader
            ArtMeshFactory.SetTexture(material, _colors);
            material.SetTextureOffset(material.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex", new Vector2(0f, (float)row / CarPalette.Height));
            if (material.HasProperty("_EmissionMap")) material.SetTexture("_EmissionMap", _lights);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", CarPalette.Smoothness);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            TownBuilder.RegisterGlow(material, Color.white);
            return material;
        }

        private static Texture2D BuildPicture(string name, System.Func<int, int, ArtColor> colorOf, bool linear)
        {
            var pixels = new Color32[CarPalette.Width * CarPalette.Height];
            for (int row = 0; row < CarPalette.Height; row++)
            {
                for (int column = 0; column < CarPalette.Width; column++)
                {
                    ArtColor c = colorOf(column, row);
                    pixels[row * CarPalette.Width + column] = new Color(c.R, c.G, c.B);
                }
            }

            // Flat squares of colour: no blending between them, near or far
            var texture = new Texture2D(CarPalette.Width, CarPalette.Height, TextureFormat.RGBA32, false, linear)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
