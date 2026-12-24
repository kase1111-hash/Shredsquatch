using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The peel on the snow: sound geometry, cheap, lying on y = 0 and no bigger than it says.</summary>
    [TestFixture]
    public class PeelArtTests
    {
        [Test]
        public void ItIsSound_Cheap_AndLiesOnTheSnow()
        {
            ArtModel model = PeelArt.Build();
            Assert.Greater(model.TriangleCount, 40);
            Assert.LessOrEqual(model.TriangleCount, PeelArt.Budget);
            Assert.LessOrEqual(model.Parts.Count, 3, "a draw call each");

            float low = float.MaxValue, high = float.MinValue, reach = 0f;
            foreach (ArtPart part in model.Parts)
            {
                Assert.AreEqual(0, part.Vertices.Count % 3, part.Name);
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, part.Name);
                foreach (Vec3 v in part.Vertices)
                {
                    Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), part.Name);
                    if (v.Y < low) low = v.Y;
                    if (v.Y > high) high = v.Y;
                    reach = System.Math.Max(reach, (float)System.Math.Sqrt(v.X * v.X + v.Z * v.Z));
                }
            }
            Assert.That(low, Is.InRange(-0.03f, 0.02f), "on the snow, a finger deep at most");
            Assert.LessOrEqual(high, PeelArt.Height + 0.01f);
            Assert.LessOrEqual(reach, PeelArt.Reach + 0.01f);
        }

        [Test]
        public void ItIsYellow_AndPaleInside()
        {
            ArtColor skin = Part("Skin").Color, inside = Part("Inside").Color;
            Assert.Greater(skin.R, 0.7f);
            Assert.Less(skin.B, 0.4f);
            Assert.Greater(inside.B, skin.B + 0.2f, "the inside is paler");
        }

        private static ArtPart Part(string name)
        {
            foreach (ArtPart part in PeelArt.Build().Parts)
            {
                if (part.Name == name) return part;
            }
            Assert.Fail("no part " + name);
            return null;
        }
    }
}
