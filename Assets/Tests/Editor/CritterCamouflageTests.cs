using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A bear's body taking on the snow, on its real renderer: everything but the dark eyes, nose
    /// and claws blends toward the snow and then wears the snow's own material, its pale muzzle
    /// and a tagged bear's collar included, and a body in its own colours or hidden carries no property block
    /// at all (a renderer with one, even an empty one, is drawn outside the SRP Batcher).
    /// </summary>
    [TestFixture]
    public class CritterCamouflageTests
    {
        private GameObject _parent;
        private Material _snow;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("CamouflageTest");
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            _snow = new Material(lit != null ? lit : Shader.Find("Standard")) { name = "Test snow" };
        }

        [TearDown]
        public void TearDown()
        {
            if (_parent != null) Object.DestroyImmediate(_parent);
            if (_snow != null) Object.DestroyImmediate(_snow);
            CritterBody.ReleaseCache();
        }

        [Test]
        public void ABear_IsBuiltWithABareNeck_AndWearsTheCollarOnlyWhenItIsPutOn()
        {
            // Whatever its parent is called: a name must not hand a bear a collar before it is tagged
            foreach (string name in new[] { "Bear", "a", "b", "CollarTest", "Bear 2" })
            {
                _parent.name = name;
                CritterBody body = CritterBody.Create(CritterKind.Bear, _parent.transform, null, _snow);
                var renderer = body.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreEqual(WildlifeArt.BareBear, body.Variant, name);
                int bare = CritterSkin.Build(WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.BareBear)).Surfaces.Count;
                int collared = CritterSkin.Build(WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.CollaredBear)).Surfaces.Count;
                Assert.AreEqual(bare, renderer.sharedMesh.subMeshCount, name);

                body.SetVariant(WildlifeArt.CollaredBear);
                Assert.AreEqual(collared, renderer.sharedMesh.subMeshCount, name);
                Assert.AreEqual(collared, renderer.sharedMaterials.Length, name);

                body.SetVariant(WildlifeArt.BareBear);
                Assert.AreEqual(bare, renderer.sharedMaterials.Length, name);
                Object.DestroyImmediate(body.gameObject);
            }
        }

        [Test]
        public void TheBear_FadesAllButItsDarkBits_AndKeepsNoBlockAtRestOrHidden()
        {
            CritterBody body = CritterBody.Create(CritterKind.Bear, _parent.transform, null, _snow);
            body.SetVariant(WildlifeArt.CollaredBear);
            var renderer = body.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsNotNull(renderer);

            CritterSkin layout = CritterSkin.Build(WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.CollaredBear));
            int[] snowy = layout.SnowSurfaces();
            int dark = layout.SurfaceIndex(WildlifeArt.DarkPart);
            Assert.AreEqual(layout.Surfaces.Count, renderer.sharedMaterials.Length, "a material per surface");
            Assert.Contains(layout.SurfaceIndex(WildlifeArt.MuzzlePart), snowy, "the muzzle goes with the fur");
            Assert.Contains(layout.SurfaceIndex(WildlifeArt.CollarPart), snowy, "so does the collar");
            Assert.IsFalse(renderer.HasPropertyBlock(), "built in its own colours: no property block");

            // Half way: every surface but the dark one blends toward the snow
            body.SetCamouflage(0.5f);
            var block = new MaterialPropertyBlock();
            foreach (int surface in snowy)
            {
                renderer.GetPropertyBlock(block, surface);
                Assert.IsTrue(block.HasColor("_BaseColor"), layout.Surfaces[surface].Name + " blends");
            }
            renderer.GetPropertyBlock(block, dark);
            Assert.IsTrue(block.isEmpty, "the eyes, nose and claws keep their own colour");

            // All the way: the snow's own material, and no blocks left on
            body.SetCamouflage(1f);
            Material[] worn = renderer.sharedMaterials;
            foreach (int surface in snowy)
            {
                Assert.IsTrue(worn[surface] == _snow, layout.Surfaces[surface].Name + " wears the snow");
            }
            Assert.IsFalse(worn[dark] == _snow, "the dark bits keep their own material");
            Assert.IsFalse(renderer.HasPropertyBlock(), "hidden: no property block");

            // And back through a blend to its own colours, with nothing left behind
            body.SetCamouflage(0.5f);
            body.SetCamouflage(0f);
            worn = renderer.sharedMaterials;
            foreach (int surface in snowy)
            {
                Assert.IsFalse(worn[surface] == _snow, layout.Surfaces[surface].Name + " wears its own material again");
            }
            Assert.IsFalse(renderer.HasPropertyBlock(), "back in its own colours: no property block");
        }
    }
}
