using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Procedural;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The needles of every evergreen wear one material with the small picture of their colours, solid and
    /// without a glow, whichever tree and whichever builder asks for it; a mesh without places in the
    /// picture gets the plain green instead.
    /// </summary>
    [TestFixture]
    public class NeedleMaterialTests
    {
        private static ArtPart NeedlesOf(ArtModel model, string name) => model.Parts.Find(p => p.Name == name);

        [Test]
        public void EveryEvergreensNeedles_WearTheOneMaterial()
        {
            Material material = NeedleMaterial.Get(null);
            Assert.IsNotNull(material);
            Assert.IsNotNull(material.GetTexture("_BaseMap"), "the picture");
            Assert.AreEqual(NeedleColours.Width, material.GetTexture("_BaseMap").width);
            Assert.AreEqual(NeedleColours.Height, material.GetTexture("_BaseMap").height);
            Assert.IsFalse(material.IsKeywordEnabled("_EMISSION"));

            foreach (ForestLayout.Species species in new[] { ForestLayout.Species.Pine, ForestLayout.Species.BlueSpruce, ForestLayout.Species.Ponderosa })
            {
                Assert.AreSame(material, ArtMeshFactory.GetMaterial(NeedlesOf(ForestArt.Model(species, 0), ForestArt.NeedlesPart), null), species.ToString());
            }
            foreach (int variant in new[] { ArtLibrary.BlueSprucePine, ArtLibrary.PonderosaPine })
            {
                Assert.AreSame(material, ArtMeshFactory.GetMaterial(NeedlesOf(ArtLibrary.Build(ArtKind.Pine, variant), "needles"), null), "pine " + variant);
            }

            // One that is not marked keeps its own colour
            Assert.AreNotSame(material, ArtMeshFactory.GetMaterial(NeedlesOf(ArtLibrary.Build(ArtKind.Pine, 0), "needles"), null));
            Assert.AreNotSame(material, ArtMeshFactory.GetPlainMaterial(NeedlesOf(ForestArt.Model(ForestLayout.Species.Pine, 0), ForestArt.NeedlesPart), null));
        }
    }
}
