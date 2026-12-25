using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Art parts as Unity meshes and materials: UVs where a texture needs them and nowhere else, a
    /// material for each colour with each texture, and ground pieces that keep the snow's own pattern
    /// off everything that is not snow.
    /// </summary>
    [TestFixture]
    public class ArtMeshFactoryTests
    {
        private static ArtPart Box(ArtTexture texture)
        {
            var b = new ModelBuilder("Box");
            b.Paint("P", new ArtColor(0.31f, 0.42f, 0.53f)).Texture(texture);
            b.Box(1f, 1f, 1f);
            return b.Build().Parts[0];
        }

        private static bool HasUvs(ArtPart part)
        {
            Mesh mesh = ArtMeshFactory.BuildMesh("Test", part);
            bool has = mesh.HasVertexAttribute(VertexAttribute.TexCoord0);
            Object.DestroyImmediate(mesh);
            return has;
        }

        [Test]
        public void ASmallMeshAfterABigOne_HasNothingOfItsLeft()
        {
            Mesh big = ArtMeshFactory.BuildMesh("Big", new ModelBuilder("Ball").Ball(40f, 3).Build().Parts[0]);
            Mesh small = ArtMeshFactory.BuildMesh("Small", new ModelBuilder("Box").Box(2f, 4f, 6f).Build().Parts[0], forCollider: true);
            try
            {
                Assert.AreEqual(20 * 64 * 3, big.vertexCount);
                Assert.AreEqual(36, small.vertexCount);
                Assert.AreEqual(36, small.triangles.Length);
                Assert.AreEqual(36, small.normals.Length);
                Assert.AreEqual(0, small.uv.Length);
                Assert.AreEqual(new Vector3(2f, 4f, 6f), small.bounds.size);
            }
            finally
            {
                Object.DestroyImmediate(big);
                Object.DestroyImmediate(small);
            }
        }

        [Test]
        public void Meshes_HaveUvsWhereATextureNeedsThem()
        {
            Assert.IsFalse(HasUvs(Box(ArtTexture.None)), "a plain part costs what it always did");
            Assert.IsTrue(HasUvs(Box(ArtTexture.Wood)));

            ArtPart given = Box(ArtTexture.None);
            foreach (Vec3 v in given.Vertices) given.Uvs.Add(new Vec2(v.X, v.Y));
            Assert.IsTrue(HasUvs(given), "its own are kept");
        }

        [Test]
        public void Materials_AreOneForEachColourAndTexture()
        {
            Material plain = ArtMeshFactory.GetMaterial(Box(ArtTexture.None), null);
            Material wood = ArtMeshFactory.GetMaterial(Box(ArtTexture.Wood), null);
            Assert.AreNotSame(plain, wood);
            Assert.AreSame(wood, ArtMeshFactory.GetMaterial(Box(ArtTexture.Wood), null));
            Assert.AreSame(plain, ArtMeshFactory.GetPlainMaterial(Box(ArtTexture.Wood), null));

            Assert.IsNull(plain.GetTexture("_BaseMap"));
            Assert.AreSame(ArtTextureCache.Get(ArtTexture.Wood), wood.GetTexture("_BaseMap"));
            Assert.Greater(wood.color.g, plain.color.g, "lifted by as much as the texture darkens");
        }

        [Test]
        public void ATexture_IsNotTiledAsTheTemplateWas()
        {
            var template = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            template.SetTextureScale("_BaseMap", new Vector2(7f, 7f));
            template.SetTextureOffset("_BaseMap", new Vector2(0.3f, 0f));
            var part = new ArtPart { Name = "P", Color = new ArtColor(0.111f, 0.222f, 0.333f), Texture = ArtTexture.Rock };
            Material material = ArtMeshFactory.GetMaterial(part, template);
            Assert.AreEqual(Vector2.one, material.GetTextureScale("_BaseMap"));
            Assert.AreEqual(Vector2.zero, material.GetTextureOffset("_BaseMap"));
            Object.DestroyImmediate(template);
        }

        [Test]
        public void GroundPieces_WearTheSnowOnTheirSnowAlone()
        {
            var snow = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Snow" };
            var plain = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Plain" };
            snow.SetFloat("_BumpScale", 0.25f);     // something only a copy of the snow would have
            plain.SetFloat("_BumpScale", 0.75f);

            var b = new ModelBuilder("Piece");
            b.Paint(GroundScatter.SnowPart, new ArtColor(1f, 1f, 1f));
            b.Box(1f, 1f, 1f);
            b.Paint("Post", new ArtColor(0.123f, 0.234f, 0.345f));
            b.Box(1f, 1f, 1f);

            GroundDetail detail = GroundDetail.Build(b.Build(), snow, plain, 0);
            try
            {
                foreach (Renderer renderer in detail.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.name == GroundScatter.SnowPart) Assert.AreSame(snow, renderer.sharedMaterial);
                    else Assert.AreEqual(0.75f, renderer.sharedMaterial.GetFloat("_BumpScale"), 1e-4f, "the post is a copy of the plain material");
                }
            }
            finally
            {
                foreach (MeshFilter filter in detail.GetComponentsInChildren<MeshFilter>()) Object.DestroyImmediate(filter.sharedMesh);
                Object.DestroyImmediate(detail.gameObject);
                Object.DestroyImmediate(snow);
                Object.DestroyImmediate(plain);
            }
        }
    }
}
