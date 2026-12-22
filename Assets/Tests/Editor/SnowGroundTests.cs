using System;
using System.IO;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using UnityEditor;
using UnityEngine;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The snow's own shader and material: there, runnable, led to by the scene, and worn by nothing painted.</summary>
    [TestFixture]
    public class SnowGroundTests
    {
        private const string ShaderName = "Shredsquatch/Snow Ground";
        private const string MaterialPath = "Assets/Materials/SnowGround.mat";

        [Test]
        public void TheShader_RunsHere_AndHasNoErrors()
        {
            Shader shader = Shader.Find(ShaderName);
            Assert.IsNotNull(shader);
            Assert.AreEqual("Assets/Shaders/SnowGround.shader", AssetDatabase.GetAssetPath(shader));
            Assert.IsTrue(shader.isSupported);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            // passCount is that of the shader in use, which is the fallback's until the pipeline has drawn a frame
            Assert.AreEqual(3, ShaderUtil.GetShaderData(shader).GetSubshader(0).PassCount, "drawn, casting a shadow, and for the depth");
        }

        [Test]
        public void TheScene_LeadsTheBuildToIt()
        {
            // The web build only carries shaders something in the scene leads to
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            Assert.IsNotNull(material);
            Assert.AreEqual(ShaderName, material.shader.name);
            string scene = File.ReadAllText(Path.Combine(Application.dataPath, "Scenes", "GameScene.unity"));
            StringAssert.Contains("_snowGroundMaterial: {fileID: 2100000, guid: " + AssetDatabase.AssetPathToGUID(MaterialPath), scene);
        }

        [Test]
        public void TheMaterial_HasThePlainSnowsLook()
        {
            // The ski tracks are drawn over it with the plain one's shader: same colour, shine and shadows
            var ground = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            var plain = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Snow.mat");
            foreach (string value in new[] { "_Smoothness", "_Metallic", "_OcclusionStrength" })
            {
                Assert.AreEqual(plain.GetFloat(value), ground.GetFloat(value), 1e-6f, value);
            }
            Assert.AreEqual(plain.GetColor("_BaseColor"), ground.GetColor("_BaseColor"));
            Assert.AreEqual(plain.renderQueue, ground.renderQueue);
        }

        [Test]
        public void NothingPainted_WearsIt()
        {
            foreach (ArtTexture texture in Enum.GetValues(typeof(ArtTexture)))
            {
                var part = new ArtPart { Name = "P", Color = new ArtColor(0.31f, 0.52f, 0.73f), Texture = texture };
                Assert.AreNotEqual(ShaderName, ArtMeshFactory.GetMaterial(part, null).shader.name, texture.ToString());
            }
        }
    }
}
