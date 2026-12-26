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
    /// once each and in the gear's own materials, and none of it on him; his goggles, gloves and hair where his hat goes on.
    /// </summary>
    [TestFixture]
    public class RiderWardrobeTests
    {
        private static readonly RiderLook[] Riders = { RiderLook.Classic, RiderLook.SpikyMerc, RiderLook.SnowBunny, RiderLook.LostHiker, RiderLook.NeonRad, RiderLook.YuleGrump, RiderLook.Scrooge };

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

        private static int Parts(ArtModel model, string name)
        {
            int count = 0;
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) count++;
            }
            return count;
        }

        private bool Mittens => _rig.Find("Glove_L").GetComponent<Renderer>().enabled && _rig.Find("Glove_R").GetComponent<Renderer>().enabled;

        [Test]
        public void Gloves_TakeTheMittensPlace_AndGiveItBack()
        {
            Wear(RiderLook.Classic);
            Assert.IsTrue(Mittens);
            foreach (GloveDefinition gloves in Gear.Gloves)
            {
                if (gloves.Type == GloveStyle.OutfitsOwn) continue;
                GearSettings.Gloves = gloves.Type;
                Assert.IsTrue(_outfit.ExtrasChanged, gloves.Name);
                Assert.IsTrue(Wear(RiderLook.Classic), gloves.Name + " are something to put on");
                Assert.IsFalse(_outfit.GearChanged, gloves.Name);
                Assert.IsFalse(Wear(RiderLook.Classic), "nothing more to do");
                Assert.IsFalse(_rig.Find("Glove_L").GetComponent<Renderer>().enabled, gloves.Name + ": the hand in the hand");
                Assert.IsFalse(_rig.Find("Glove_R").GetComponent<Renderer>().enabled, gloves.Name + ": the hand in the hand");

                ArtModel left = GloveArt.Build(gloves.Type, true), right = GloveArt.Build(gloves.Type, false);
                Assert.AreEqual(Parts(left, GloveArt.GlovePart) + Parts(right, GloveArt.GlovePart), Wearing(GearSurface.Glove), gloves.Name);
                Assert.AreEqual(Parts(left, GloveArt.CuffPart) + Parts(right, GloveArt.CuffPart), Wearing(GearSurface.GloveTrim), gloves.Name);
            }

            // They are seen from inside the head too, and with a snowball in the hand
            _outfit.SetFirstPerson(true);
            _outfit.SetGearState(false, true);
            foreach (string hand in new[] { "Socket_HandLeft", "Socket_HandRight" })
            {
                foreach (Renderer renderer in _rig.Find(hand).GetComponentsInChildren<Renderer>(false))
                {
                    Assert.AreNotEqual(ShadowCastingMode.ShadowsOnly, renderer.shadowCastingMode, hand + ": " + renderer.name);
                }
            }
            Assert.IsFalse(Mittens);
            _outfit.SetFirstPerson(false);

            GearSettings.Gloves = GloveStyle.OutfitsOwn;
            Assert.IsTrue(Wear(RiderLook.Classic));
            Assert.IsTrue(Mittens);
            Assert.AreEqual(0, Wearing(GearSurface.Glove));
        }

        // How many renderers of the outfit's own lie on the head without this layer
        private static int HeadWithout(RiderLook look, RiderLayer layer)
        {
            int count = 0;
            foreach (RiderGear gear in RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black).Gear)
            {
                if (gear.Socket == RiderSocket.Head && gear.Layer != layer) count += gear.Build().Parts.Count;
            }
            return count;
        }

        private int OnTheHead => _rig.Find("Socket_Head").GetComponentsInChildren<Renderer>(false).Length;

        [Test]
        public void Goggles_TakeThePlaceOfTheOutfits_AndNoneTakesThemOff()
        {
            // Its own hat is on: only the eyewear differs
            Wear(RiderLook.NeonRad);
            int own = OnTheHead;
            GearSettings.Goggles = GoggleStyle.None;
            Assert.IsTrue(_outfit.ExtrasChanged);
            Assert.IsTrue(Wear(RiderLook.NeonRad));
            int bare = OnTheHead;
            Assert.AreEqual(HeadWithout(RiderLook.NeonRad, RiderLayer.Eyewear), bare);

            foreach (GoggleDefinition goggles in Gear.Goggles)
            {
                if (!Gear.HasColors(goggles.Type)) continue;
                GearSettings.Goggles = goggles.Type;
                Assert.IsTrue(Wear(RiderLook.NeonRad), goggles.Name);
                ArtModel model = GoggleArt.Build(goggles.Type);
                Assert.AreEqual(bare + model.Parts.Count, OnTheHead, goggles.Name);
                Assert.AreEqual(Parts(model, GoggleArt.LensPart), Wearing(GearSurface.GoggleLens), goggles.Name);
                Assert.AreEqual(Parts(model, GoggleArt.FramePart), Wearing(GearSurface.GoggleFrame), goggles.Name);
            }

            GearSettings.Goggles = GoggleStyle.OutfitsOwn;
            Assert.IsTrue(Wear(RiderLook.NeonRad));
            Assert.AreEqual(own, OnTheHead);
        }

        [Test]
        public void Hair_IsUnderAnyHat_AndItsStrandsHangWhereTheySay()
        {
            GearSettings.Hat = HatStyle.EarFlap;
            Wear(RiderLook.LostHiker);
            int hat = Wearing(GearSurface.Hat);
            Assert.Greater(hat, 0);
            foreach (HairDefinition hair in Gear.Hairs)
            {
                if (hair.Type == HairStyle.OutfitsOwn) continue;
                GearSettings.Hair = hair.Type;
                Assert.IsTrue(Wear(RiderLook.LostHiker), hair.Name);
                Assert.AreEqual(hat, Wearing(GearSurface.Hat), "the hat stays on over " + hair.Name);

                int parts = Parts(HairArt.Build(hair.Type), HairArt.HairPart);
                foreach (HairStrand strand in HairArt.Strands(hair.Type)) parts += Parts(strand.Model, HairArt.HairPart);
                Assert.AreEqual(parts, Wearing(GearSurface.Hair), hair.Name);

                Transform head = _rig.Find("Socket_Head");
                var hung = new List<Transform>();
                foreach (HairStrand strand in HairArt.Strands(hair.Type))
                {
                    Transform at = (strand.Parent < 0 ? head : hung[strand.Parent]).Find(strand.Name);
                    Assert.IsNotNull(at, hair.Name + ": " + strand.Name);
                    Assert.Less(Vector3.Distance(new Vector3(strand.Anchor.X, strand.Anchor.Y, strand.Anchor.Z), at.localPosition), 1e-4f, strand.Name);
                    hung.Add(at);
                }

                // The head goes on being held where it was: nothing here may throw, and a reset is always safe
                for (int i = 0; i < 5; i++) _outfit.StepHat(1f / 60f);
                _outfit.KickHat(1f);
                _outfit.ResetHat();
            }

            GearSettings.Hair = HairStyle.OutfitsOwn;
            Assert.IsTrue(Wear(RiderLook.LostHiker));
            Assert.AreEqual(0, Wearing(GearSurface.Hair));
        }

        [Test]
        public void ACostume_KeepsItsOwnOnHeadAndHands()
        {
            GearSettings.Goggles = GoggleStyle.Retro;
            GearSettings.Gloves = GloveStyle.Mittens;
            GearSettings.Hair = HairStyle.Pigtails;
            foreach (RiderLook look in new[] { RiderLook.ToySoldier, RiderLook.SpikyMerc, RiderLook.SnowBunny })
            {
                Wear(look);
                Assert.IsFalse(_outfit.ExtrasChanged, look.ToString());
                Assert.IsTrue(Mittens, look.ToString());
                foreach (GearSurface surface in new[] { GearSurface.GoggleFrame, GearSurface.GoggleLens, GearSurface.Glove, GearSurface.GloveTrim, GearSurface.Hair })
                {
                    Assert.AreEqual(0, Wearing(surface), look + ": " + surface);
                }
            }
            Wear(RiderLook.NeonRad);
            Assert.IsFalse(Mittens, "he takes them");
        }

        [TestCase(RiderLook.Classic, 1)]
        [TestCase(RiderLook.LostHiker, 0)]      // a beard and no mouth
        [TestCase(RiderLook.NeonRad, 1)]
        public void TheSkinTone_IsWornByHeadFaceAndBareFingers(RiderLook look, int mouths)
        {
            Wear(look);
            Assert.AreEqual(2, Wearing(GearSurface.Skin), "the head, and the nose and ears");
            Assert.AreEqual(mouths, Wearing(GearSurface.Lips));
            GearSettings.SetColor(GearSlot.Skin, Gear.SkinTones[6]);
            Assert.IsFalse(_outfit.GearChanged, "nothing to put on");
            Assert.AreEqual(CosmeticColor.FromHex(Gear.SkinTones[6]).G, _rig.Find("Head").GetComponent<Renderer>().sharedMaterial.color.g, 0.01f);

            GearSettings.Gloves = GloveStyle.Fingerless;
            Wear(look);
            int fingers = Parts(GloveArt.Build(GloveStyle.Fingerless, true), GloveArt.SkinPart) + Parts(GloveArt.Build(GloveStyle.Fingerless, false), GloveArt.SkinPart);
            Assert.AreEqual(2 + fingers, Wearing(GearSurface.Skin));

            // The one body, in a costume and out of it again
            Wear(RiderLook.SpikyMerc);
            Assert.AreEqual(0, Wearing(GearSurface.Skin));
            Wear(look);
            Assert.AreEqual(2 + fingers, Wearing(GearSurface.Skin));
        }

        [Test]
        public void ACostume_HasASkinOfItsOwn()
        {
            GearSettings.SetColor(GearSlot.Skin, Gear.SkinTones[7]);
            foreach (RiderLook look in new[] { RiderLook.ToySoldier, RiderLook.SpikyMerc, RiderLook.SnowBunny, RiderLook.YuleGrump, RiderLook.Scrooge })
            {
                Wear(look);
                Assert.AreEqual(0, Wearing(GearSurface.Skin), look.ToString());
                Assert.AreEqual(0, Wearing(GearSurface.Lips), look.ToString());
            }
        }

        [Test]
        public void AColour_OrADesign_IsNothingToPutOn()
        {
            GearSettings.Goggles = GoggleStyle.Wide;
            GearSettings.Gloves = GloveStyle.Gloves;
            GearSettings.Hair = HairStyle.Long;
            Wear(RiderLook.Classic);
            GearSettings.SetColor(GearSlot.GoggleLens, 0x10FFFF);
            GearSettings.SetColor(GearSlot.Glove, 0xFF10FF);
            GearSettings.SetColor(GearSlot.Hair, 0x10FF10);
            Assert.AreEqual(1f, GearLook.For(GearSurface.GoggleLens).color.g, 0.01f);
            Assert.IsFalse(_outfit.GearChanged);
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
            GearSettings.Hair = HairStyle.Long;
            GearSettings.Goggles = GoggleStyle.Classic;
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
                AssertUvs(look.ToString());
            }

            // The gloves, the goggles and the hair, whose cloth goes with the style
            for (int i = 0; i < Gear.Goggles.Length; i++)
            {
                GearSettings.Goggles = (GoggleStyle)i;
                GearSettings.Gloves = (GloveStyle)(i % Gear.Gloves.Length);
                GearSettings.Hair = (HairStyle)(i % Gear.Hairs.Length);
                Wear(RiderLook.Classic);
                AssertUvs(GearSettings.Goggles + ", " + GearSettings.Gloves + ", " + GearSettings.Hair);
            }
        }

        private void AssertUvs(string who)
        {
            foreach (Renderer renderer in Drawn())
            {
                Material material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty("_BaseMap") || material.GetTexture("_BaseMap") == null) continue;
                Mesh mesh = MeshOf(renderer);
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.TexCoord0), who + ": " + renderer.name);
            }
        }

        [Test]
        public void AWholeRider_IsNotTooMuchToDraw()
        {
            GearSettings.Hat = HatStyle.Bobble;
            Wear(RiderLook.Classic);
            // Thirty-eight of them since the face has eyes behind its goggles
            AssertDraws(38, 10200, "the classic rider as he comes");

            // The most without the goggles, gloves and hair of his choice, both with ear flaps: 42 renderers on the
            // lost hiker, 10,076 triangles on the classic rider
            foreach (RiderLook look in Riders)
            {
                foreach (HatStyle hat in System.Enum.GetValues(typeof(HatStyle)))
                {
                    GearSettings.Hat = hat;
                    Wear(look);
                    AssertDraws(MostRenderers, MostTriangles, look + " in " + hat);
                }
            }

            // With them, under the hat with the most to it: every pair of gloves with every hair, and the goggles in turn
            GearSettings.Hat = HatStyle.EarFlap;
            foreach (RiderLook look in Riders)
            {
                for (int i = 0; i < Gear.Hairs.Length * Gear.Gloves.Length; i++)
                {
                    GearSettings.Hair = (HairStyle)(i % Gear.Hairs.Length);
                    GearSettings.Gloves = (GloveStyle)(i / Gear.Hairs.Length);
                    GearSettings.Goggles = (GoggleStyle)(i % Gear.Goggles.Length);
                    Wear(look);
                    AssertDraws(MostRenderers, MostTriangles, look + " in " + GearSettings.Hair + ", " + GearSettings.Gloves + " and " + GearSettings.Goggles);
                }
            }
            GearSettings.Hair = HairStyle.Long;
            GearSettings.Gloves = GloveStyle.Fingerless;
            GearSettings.Goggles = GoggleStyle.Retro;

            // Every jacket and pair of pants, under it all
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                foreach (PantsDefinition pants in Gear.Pants)
                {
                    GearSettings.Jacket = jacket.Type;
                    GearSettings.Pants = pants.Type;
                    Wear(RiderLook.Classic);
                    AssertDraws(MostRenderers, MostTriangles, jacket.Name + " and " + pants.Name);
                }
            }
        }

        // Fifty-four is the lost hiker with everything on: long hair in seven pieces, gloves in three a hand
        private const int MostRenderers = 54, MostTriangles = 11700;

        private void AssertDraws(int renderers, int triangles, string who)
        {
            List<Renderer> drawn = Drawn();
            Assert.LessOrEqual(drawn.Count, renderers, who);

            long corners = 0;
            foreach (Renderer renderer in drawn)
            {
                Mesh mesh = MeshOf(renderer);
                for (int i = 0; i < mesh.subMeshCount; i++) corners += (long)mesh.GetIndexCount(i);
            }
            Assert.LessOrEqual(corners / 3, triangles, who);
        }

        // A cape is a skin on its joints, everything else a mesh of its own
        private static Mesh MeshOf(Renderer renderer)
        {
            return renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
        }

        private int Shown(string socket) => _rig.Find(socket).GetComponentsInChildren<Renderer>(false).Length;

        [Test]
        public void TheCane_IsInTheHandWhileItIsFree_AndOnTheBackElse()
        {
            Wear(RiderLook.Scrooge);
            int hand = Shown("Socket_HandRight"), back = Shown("Socket_Torso");
            Assert.IsTrue(_outfit.HoldsHat);

            _outfit.SetGearState(false, true, false);
            Assert.AreEqual(back + 2, Shown("Socket_Torso"), "at once onto the back");
            _outfit.SetGearState(false, false, true);
            Assert.AreEqual(back + 2, Shown("Socket_Torso"), "not back in the hand between two throws");
            for (int i = 0; i < 40; i++) _outfit.StepHat(1f / 60f);
            Assert.AreEqual(hand, Shown("Socket_HandRight"));
            Assert.AreEqual(back, Shown("Socket_Torso"));

            Wear(RiderLook.Classic);
            Assert.IsFalse(_outfit.HoldsHat);
        }

        [TestCase(RiderLook.Classic, GloveStyle.OutfitsOwn)]
        [TestCase(RiderLook.Classic, GloveStyle.Fingerless)]
        [TestCase(RiderLook.YuleGrump, GloveStyle.OutfitsOwn)]
        public void TheRightHand_ClosesRoundWhatItHolds_AndOpensAgain(RiderLook look, GloveStyle gloves)
        {
            GearSettings.Gloves = gloves;
            Wear(look);
            var mitten = _rig.Find("Glove_R").GetComponent<MeshFilter>();
            var other = _rig.Find("Glove_L").GetComponent<MeshFilter>();
            Mesh open = mitten.sharedMesh;
            int shown = Shown("Socket_HandRight"), left = Shown("Socket_HandLeft");

            for (int throws = 0; throws < 2; throws++)
            {
                _outfit.SetGearState(false, true, false);
                Assert.AreEqual(shown + 1, Shown("Socket_HandRight"), "the one hand, and the ball in it");
                Assert.AreEqual(gloves == GloveStyle.OutfitsOwn, mitten.sharedMesh != open);
                Assert.AreSame(open, other.sharedMesh, "the other holds nothing");
                Assert.AreEqual(left, Shown("Socket_HandLeft"));

                _outfit.SetGearState(false, false);
                Assert.AreEqual(shown, Shown("Socket_HandRight"));
                Assert.AreSame(open, mitten.sharedMesh);
            }

            // Changed with a ball in the hand: the next outfit's is closed as well
            _outfit.SetGearState(false, true, false);
            Wear(RiderLook.LostHiker);
            _outfit.SetGearState(false, false);
            Assert.AreSame(open, mitten.sharedMesh);
        }

        [Test]
        public void TheCape_HangsFromTheTorso_AndIsFoldedAwayUnderTheGoldSkis()
        {
            Wear(RiderLook.Scrooge);
            Transform cape = _rig.Find("Socket_Torso/" + RiderCape.Name);
            Assert.IsNotNull(cape);
            var skin = cape.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.AreEqual(2, skin.sharedMesh.subMeshCount);
            Assert.AreEqual(CapeArt.Joints + 1, skin.bones.Length);
            Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length);

            _outfit.SetFirstPerson(true);
            Assert.AreEqual(ShadowCastingMode.ShadowsOnly, skin.shadowCastingMode);
            _outfit.SetFirstPerson(false);

            _outfit.ShowGoldSkis(true);
            Assert.IsFalse(cape.gameObject.activeSelf);

            Wear(RiderLook.Classic);
            Assert.AreEqual(0, _rig.GetComponentsInChildren<SkinnedMeshRenderer>(false).Length);
        }
    }
}
