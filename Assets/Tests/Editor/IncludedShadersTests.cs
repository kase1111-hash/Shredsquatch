using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The shaders that only code asks for, by name: no material in a scene leads the build to them, so
    /// they are on the list of shaders that are always built. Each has one variant, or the web build
    /// would carry every one of them.
    /// </summary>
    [TestFixture]
    public class IncludedShadersTests
    {
        [TestCase("Shredsquatch/Soft Trail", "Assets/Shaders/SoftTrail.shader")]
        [TestCase("Shredsquatch/Ghost Rider", "Assets/Shaders/GhostRider.shader")]
        [TestCase("Shredsquatch/View", "Assets/Shaders/View.shader")]
        [TestCase("Shredsquatch/Snowfall", "Assets/Shaders/Snowfall.shader")]
        public void Shader_IsInEveryBuild_WithOneVariant(string name, string path)
        {
            Shader shader = Shader.Find(name);
            Assert.IsNotNull(shader, name);
            Assert.AreEqual(path, AssetDatabase.GetAssetPath(shader));
            Assert.IsTrue(shader.isSupported, name);

            string settings = File.ReadAllText(Path.Combine(Application.dataPath, "..", "ProjectSettings", "GraphicsSettings.asset"));
            int from = settings.IndexOf("m_AlwaysIncludedShaders:", System.StringComparison.Ordinal);
            int to = settings.IndexOf("m_PreloadedShaders", System.StringComparison.Ordinal);
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(path), settings.Substring(from, to - from));

            string source = File.ReadAllText(Path.Combine(Application.dataPath, "..", path));
            StringAssert.DoesNotContain("multi_compile", source);
            StringAssert.DoesNotContain("shader_feature", source);
        }
    }
}
