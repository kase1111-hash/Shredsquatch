using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Procedural;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Who wears what: the player's board, bindings, boots and hat on every look but the toy soldier,
    /// once each and in the gear's own materials, and none of it on him.
    /// </summary>
    [TestFixture]
    public class RiderWardrobeTests
    {
        private static readonly RiderLook[] Riders = { RiderLook.Classic, RiderLook.SpikyMerc, RiderLook.SnowBunny, RiderLook.LostHiker, RiderLook.NeonRad };

        private GearPrefsKeeper _kept;
        private GameObject _root;
        private Transform _rig;
        private Transform _block;
        private RiderOutfit _outfit;

        [SetUp]
        public void SetUp()
        {
            _kept = new GearPrefsKeeper();
            _root = new GameObject("RiderRig");
            _rig = _root.transform;
            _block = ProceduralRig.CreatePart("Snowboard", PrimitiveType.Cube, _rig, null);
            _block.localScale = new Vector3(RiderProportions.BoardWidth, RiderProportions.BoardThickness, RiderProportions.BoardLength);
            _outfit = new RiderOutfit(new RiderBody(_rig, _block, null), null, false);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            _kept.Restore();
        }

        private bool Wear(RiderLook look) => _outfit.Wear(look, new ArtColor(0.2f, 0.5f, 0.2f), new ArtColor(0.1f, 0.3f, 0.1f));

        // The renderers that draw something now, wherever they hang on the rig
        private List<Renderer> Drawn()
        {
            var drawn = new List<Renderer>();
            foreach (Renderer renderer in _root.GetComponentsInChildren<Renderer>(false))
            {
                if (renderer.enabled) drawn.Add(renderer);
            }
            return drawn;
        }

        private int Wearing(GearSurface surface)
        {
            Material material = GearLook.For(surface);
            int count = 0;
            foreach (Renderer renderer in Drawn())
            {
                if (renderer.sharedMaterial == material) count++;
            }
            return count;
        }

        [TestCaseSource(nameof(Riders))]
        public void ARider_HasOneBoard_AndOnePairOfBoots(RiderLook look)
        {
            Assert.IsTrue(Wear(look));
            foreach (GearSurface surface in new[] { GearSurface.BoardTop, GearSurface.BoardBase, GearSurface.BoardEdge, GearSurface.Bindings, GearSurface.Straps, GearSurface.Metal })
            {
                Assert.AreEqual(1, Wearing(surface), surface.ToString());
            }
            Assert.AreEqual(3, Wearing(GearSurface.Boots), "both shells in one, and a shaft on either shin");
            Assert.AreEqual(3, Wearing(GearSurface.BootTrim));

            Assert.IsFalse(_block.GetComponent<Renderer>().enabled, "the block under the board");
            Assert.IsFalse(_rig.Find("Boot_L").GetComponent<Renderer>().enabled, "the boot in the boot");
            Assert.IsFalse(_rig.Find("Boot_R").GetComponent<Renderer>().enabled, "the boot in the boot");
            Assert.AreEqual(0, _rig.Find("Socket_FootLeft").GetComponentsInChildren<Renderer>(false).Length, "no second boot");
            Assert.AreEqual(8, _block.Find("Socket_Board").GetComponentsInChildren<Renderer>(false).Length, "no second deck");
        }

        [Test]
        public void TheToySoldier_IsMouldedInOnePiece()
        {
            GearSettings.Hat = HatStyle.Bobble;
            Wear(RiderLook.Classic);
            Assert.IsTrue(Wear(RiderLook.ToySoldier));
            foreach (GearSurface surface in System.Enum.GetValues(typeof(GearSurface)))
            {
                Assert.AreEqual(0, Wearing(surface), surface.ToString());
            }
            Assert.IsFalse(_outfit.HatChanged, "he keeps his helmet, whatever is chosen");
            Assert.Greater(_rig.Find("Socket_FootLeft").GetComponentsInChildren<Renderer>(false).Length, 0, "his own boots");
            Assert.Greater(_block.Find("Socket_Board").GetComponentsInChildren<Renderer>(false).Length, 0, "and his base");
        }

        [Test]
        public void AHat_IsPutOnInPlaceOfTheOutfits_AndTakenOffAgain()
        {
            Wear(RiderLook.NeonRad);
            int own = _rig.Find("Socket_Head").GetComponentsInChildren<Renderer>(false).Length;
            Assert.AreEqual(0, Wearing(GearSurface.Hat));

            GearSettings.Hat = HatStyle.Bobble;
            Assert.IsTrue(_outfit.HatChanged);
            Assert.IsTrue(Wear(RiderLook.NeonRad), "another hat is something to put on");
            Assert.IsFalse(_outfit.HatChanged);
            Assert.AreEqual(1, Wearing(GearSurface.Hat));
            Assert.AreEqual(1, Wearing(GearSurface.HatPom));
            Assert.IsFalse(Wear(RiderLook.NeonRad), "nothing more to do");

            GearSettings.Hat = HatStyle.OutfitsOwn;
            Assert.IsTrue(Wear(RiderLook.NeonRad));
            Assert.AreEqual(0, Wearing(GearSurface.Hat));
            Assert.AreEqual(own, _rig.Find("Socket_Head").GetComponentsInChildren<Renderer>(false).Length);
        }

        [Test]
        public void TheClassicRidersOwnHat_IsTheBobbleHat()
        {
            Wear(RiderLook.Classic);
            Assert.AreEqual(1, Wearing(GearSurface.Hat));
            Assert.AreEqual(1, Wearing(GearSurface.HatPom));

            GearSettings.Hat = HatStyle.Bobble;
            Assert.IsFalse(_outfit.HatChanged, "he has it on");
            Assert.IsFalse(Wear(RiderLook.Classic));

            GearSettings.Hat = HatStyle.EarFlap;
            Assert.IsTrue(_outfit.HatChanged);
            Assert.IsTrue(Wear(RiderLook.Classic));
        }

        private Mesh Piece(string name) => _rig.Find(name).GetComponent<MeshFilter>().sharedMesh;

        [Test]
        public void Clothes_AreThePlayers_AndOnlyTheClassicRiderWearsThem()
        {
            Wear(RiderLook.Classic);
            Assert.AreEqual(5, Wearing(GearSurface.Jacket), "the torso and both halves of either sleeve");
            Assert.AreEqual(5, Wearing(GearSurface.Pants), "two legs and the seat");
            Assert.AreEqual(3, Wearing(GearSurface.JacketTrim), "the ribbing, and either cuff");
            Mesh body = Piece("Torso"), thigh = Piece("Thigh_L");

            GearSettings.Jacket = JacketStyle.Puffer;
            GearSettings.Pants = PantsStyle.Cargo;
            Assert.IsTrue(_outfit.ClothesChanged);
            Assert.IsTrue(Wear(RiderLook.Classic), "another jacket is something to put on");
            Assert.IsFalse(_outfit.ClothesChanged);
            Assert.IsFalse(Wear(RiderLook.Classic), "nothing more to do");
            Assert.AreNotSame(body, Piece("Torso"));
            Assert.AreNotSame(thigh, Piece("Thigh_L"));
            Assert.AreNotSame(Piece("Thigh_L"), Piece("Thigh_R"), "a pocket on either outside");
            Assert.AreEqual(5, Wearing(GearSurface.Jacket));
            Assert.AreEqual(5, Wearing(GearSurface.Pants));
            Assert.AreEqual(0, Wearing(GearSurface.JacketTrim), "its trim is in its cloth");

            // A costume is a costume
            Wear(RiderLook.LostHiker);
            Assert.AreSame(body, Piece("Torso"));
            Assert.AreSame(thigh, Piece("Thigh_L"));
            Assert.AreEqual(0, Wearing(GearSurface.Jacket));
            Assert.AreEqual(0, Wearing(GearSurface.Pants));
            GearSettings.Jacket = JacketStyle.Zigzag;
            Assert.IsFalse(_outfit.ClothesChanged, "nothing to him");

            GearSettings.Jacket = JacketStyle.Classic;
            GearSettings.Pants = PantsStyle.Classic;
            Wear(RiderLook.Classic);
            Assert.AreSame(body, Piece("Torso"));
            Assert.AreEqual(3, Wearing(GearSurface.JacketTrim));
        }

        [Test]
        public void AColour_OrADesign_IsNothingToPutOn()
        {
            Wear(RiderLook.Classic);
            GearSettings.SetColor(GearSlot.Straps, 0xFF2040);
            GearSettings.SetColor(GearSlot.Hat, 0x20FF40);
            GearSettings.SetColor(GearSlot.Jacket, 0x2040FF);
            GearSettings.SetColor(GearSlot.PantsTrim, 0xFFFFFF);
            Assert.IsFalse(_outfit.HatChanged);
            Assert.IsFalse(_outfit.ClothesChanged);
            Assert.IsFalse(Wear(RiderLook.Classic));
        }

        [Test]
        public void TheBoots_HaveTheOutfitsColour()
        {
            foreach (RiderLook look in Riders)
            {
                Wear(look);
                ArtColor own = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black).BootColor;
                Assert.AreEqual(own.R, GearLook.For(GearSurface.Boots).color.r, 0.01f, look.ToString());
                Assert.AreEqual(own.B, GearLook.For(GearSurface.Boots).color.b, 0.01f, look.ToString());
            }
        }

        [Test]
        public void InFirstPerson_TheWholeHead_IsOnlyAShadow()
        {
            GearSettings.Hat = HatStyle.Bobble;
            Wear(RiderLook.Classic);
            _outfit.SetFirstPerson(true);
            AssertHead(ShadowCastingMode.ShadowsOnly);

            // A hat changed while the camera is in the head is not in its way either
            GearSettings.Hat = HatStyle.EarFlap;
            Wear(RiderLook.Classic);
            AssertHead(ShadowCastingMode.ShadowsOnly);
            foreach (Renderer renderer in _block.GetComponentsInChildren<Renderer>(false))
            {
                Assert.AreNotEqual(ShadowCastingMode.ShadowsOnly, renderer.shadowCastingMode, renderer.name + ": the board is seen from up there");
            }

            _outfit.SetFirstPerson(false);
            AssertHead(ShadowCastingMode.On);
        }

        private void AssertHead(ShadowCastingMode mode)
        {
            Renderer[] head = _rig.Find("Socket_Head").GetComponentsInChildren<Renderer>(true);
            Assert.Greater(head.Length, 1);
            foreach (Renderer renderer in head) Assert.AreEqual(mode, renderer.shadowCastingMode, renderer.name);
        }

        [Test]
        public void ATexture_IsOnlyWornWhereThereAreUvsForIt()
        {
            foreach (RiderLook look in System.Enum.GetValues(typeof(RiderLook)))
            {
                Wear(look);
                foreach (Renderer renderer in Drawn())
                {
                    Material material = renderer.sharedMaterial;
                    if (material == null || !material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null) continue;
                    Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                    Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord0), look + ": " + renderer.name);
                }
            }
        }

        [Test]
        public void AWholeRider_IsNotTooMuchToDraw()
        {
            GearSettings.Hat = HatStyle.Bobble;
            Wear(RiderLook.Classic);
            // Thirty-seven of them since the pants' seat became a part of its own
            AssertDraws(37, 10000, "the classic rider as he comes");

            // The most today, both with ear flaps: 42 renderers on the lost hiker, 10,076 triangles on the classic rider
            foreach (RiderLook look in Riders)
            {
                foreach (HatStyle hat in System.Enum.GetValues(typeof(HatStyle)))
                {
                    GearSettings.Hat = hat;
                    Wear(look);
                    AssertDraws(43, 10200, look + " in " + hat);
                }
            }

            // Every jacket and pair of pants, under the hat with the most to it
            GearSettings.Hat = HatStyle.EarFlap;
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                foreach (PantsDefinition pants in Gear.Pants)
                {
                    GearSettings.Jacket = jacket.Type;
                    GearSettings.Pants = pants.Type;
                    Wear(RiderLook.Classic);
                    AssertDraws(43, 10200, jacket.Name + " and " + pants.Name);
                }
            }
        }

        private void AssertDraws(int renderers, int triangles, string who)
        {
            List<Renderer> drawn = Drawn();
            Assert.LessOrEqual(drawn.Count, renderers, who);

            long corners = 0;
            foreach (Renderer renderer in drawn) corners += (long)renderer.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0);
            Assert.LessOrEqual(corners / 3, triangles, who);
        }
    }
}
