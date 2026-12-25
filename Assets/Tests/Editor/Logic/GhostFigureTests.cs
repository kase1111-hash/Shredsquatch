using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The ghost's body: the rider's, in every outfit and hat, light enough to draw three times.</summary>
    [TestFixture]
    public class GhostFigureTests
    {
        private const int Budget = 11700;

        [Test]
        public void EveryOutfitInEveryHat_IsWhole_AndWithinItsBudget()
        {
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                foreach (HatStyle hat in Enum.GetValues(typeof(HatStyle)))
                {
                    GhostFigure figure = GhostFigure.Build(look, hat);
                    string name = look + " in " + hat;
                    Assert.Greater(figure.Triangles.Count, 0, name);
                    Assert.AreEqual(0, figure.Triangles.Count % 3, name);
                    Assert.LessOrEqual(figure.Triangles.Count / 3, Budget, name);
                    Assert.Less(figure.Positions.Count, 65536, name);
                    Assert.AreEqual(figure.Positions.Count, figure.Normals.Count, name);
                    Assert.AreEqual(figure.Positions.Count, figure.Bones.Count, name);

                    var used = new bool[GhostFigure.BoneCount];
                    foreach (int v in figure.Triangles) used[figure.Bones[v]] = true;
                    foreach (RiderSocket socket in new[] { RiderSocket.Head, RiderSocket.Torso, RiderSocket.HandLeft, RiderSocket.HandRight,
                        RiderSocket.ThighLeft, RiderSocket.ShinRight, RiderSocket.Board })
                    {
                        Assert.IsTrue(used[(int)socket], name + " has no " + socket);
                    }
                    bool toy = look == RiderLook.ToySoldier;
                    Assert.AreEqual(toy, used[(int)RiderSocket.FootLeft] && used[(int)RiderSocket.FootRight], name + ": only the toy's boots are not the board's");
                    Assert.AreEqual(figure.HasPom, used[GhostFigure.PomBone], name);
                    Assert.AreEqual(figure.HasTies, used[GhostFigure.TiesBone], name);

                    foreach (Vec3 n in figure.Normals)
                    {
                        Assert.AreEqual(1.0, Math.Sqrt(n.X * n.X + n.Y * n.Y + n.Z * n.Z), 0.02, name);
                    }
                }
            }
        }

        [Test]
        public void TheClothes_AreOnItToo_AndOnlyOnTheOutfitThatWearsThem()
        {
            GhostFigure plain = GhostFigure.Build(RiderLook.Classic, HatStyle.EarFlap);
            foreach (JacketDefinition jacket in Gear.Jackets)
            {
                foreach (PantsDefinition pants in Gear.Pants)
                {
                    // The jacket's place in a pair says nothing about the pants': a few of each will do
                    if (((int)jacket.Type + (int)pants.Type) % 3 != 0 && jacket.Type != JacketStyle.Puffer) continue;
                    var clothes = new RiderClothes(jacket.Type, pants.Type);
                    GhostFigure figure = GhostFigure.Build(RiderLook.Classic, HatStyle.EarFlap, clothes);
                    Assert.LessOrEqual(figure.Triangles.Count / 3, Budget, clothes.ToString());
                    Assert.Less(figure.Positions.Count, 65536, clothes.ToString());
                    foreach (Vec3 n in figure.Normals) Assert.AreEqual(1f, n.Length, 0.02f, clothes.ToString());
                    if (!clothes.Equals(default)) Assert.AreNotEqual(plain.Triangles.Count, figure.Triangles.Count, clothes + " has a shape of its own");
                }
            }

            var chosen = new RiderClothes(JacketStyle.Puffer, PantsStyle.Bibs);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderClothes worn = GhostFigure.ClothesOf(look, chosen);
                Assert.IsTrue(worn.Equals(look == RiderLook.Classic ? chosen : default), look.ToString());
            }
        }

        [Test]
        public void WhatHisHeadAndHandsWear_IsOnItToo_WithinItsBudget()
        {
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            foreach (HairDefinition hair in Gear.Hairs)
            foreach (GloveDefinition gloves in Gear.Gloves)
            {
                // Which goggles go with which gloves makes no difference to either: each is seen a few times
                var goggles = (GoggleStyle)(((int)hair.Type * Gear.Gloves.Length + (int)gloves.Type) % Gear.Goggles.Length);
                var extras = new RiderExtras(goggles, gloves.Type, hair.Type);
                GhostFigure figure = GhostFigure.Build(look, HatStyle.EarFlap, default, extras);
                string name = look + " in " + extras;
                Assert.LessOrEqual(figure.Triangles.Count / 3, Budget, name);
                Assert.Less(figure.Positions.Count, 65536, name);
                Assert.AreEqual(figure.Positions.Count, figure.Normals.Count, name);
                Assert.AreEqual(figure.Positions.Count, figure.Bones.Count, name);

                bool takes = GhostFigure.ExtrasOf(look, extras).Equals(extras);
                Assert.AreEqual(takes ? HairArt.Strands(hair.Type).Count : 0, figure.Strands.Count, name);
                var used = new bool[GhostFigure.BoneCount];
                foreach (int v in figure.Triangles) used[figure.Bones[v]] = true;
                for (int i = 0; i < HairArt.MostStrands; i++)
                {
                    bool hangs = i < figure.Strands.Count && figure.Strands[i].Model.TriangleCount > 0;
                    Assert.AreEqual(hangs, used[GhostFigure.HairBone + i], name + ", strand " + i);
                }
            }
        }

        [Test]
        public void TheExtras_AreTheOutfitsOwn_WhereItTakesNoOthers()
        {
            var chosen = new RiderExtras(GoggleStyle.Retro, GloveStyle.Fingerless, HairStyle.Long);
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                bool takes = look == RiderLook.Classic || look == RiderLook.LostHiker || look == RiderLook.NeonRad;
                Assert.IsTrue(GhostFigure.ExtrasOf(look, chosen).Equals(takes ? chosen : default), look.ToString());
            }
            Assert.IsTrue(new RiderExtras((GoggleStyle)99, (GloveStyle)(-1), (HairStyle)50).Equals(default), "unknown numbers");
        }

        // The body's own mittens go where the gloves come: a hand is in one of them
        [Test]
        public void Gloves_TakeTheMittensPlace()
        {
            int own = OnHands(GhostFigure.Build(RiderLook.Classic, HatStyle.OutfitsOwn));
            foreach (GloveDefinition gloves in Gear.Gloves)
            {
                if (gloves.Type == GloveStyle.OutfitsOwn) continue;
                int worn = OnHands(GhostFigure.Build(RiderLook.Classic, HatStyle.OutfitsOwn, default, new RiderExtras(default, gloves.Type, default)));
                Assert.AreEqual(GloveArt.Build(gloves.Type, true).TriangleCount + GloveArt.Build(gloves.Type, false).TriangleCount, worn, gloves.Name);
            }
            Assert.Greater(own, 0);
        }

        private static int OnHands(GhostFigure figure)
        {
            int count = 0;
            for (int i = 0; i < figure.Triangles.Count; i += 3)
            {
                int bone = figure.Bones[figure.Triangles[i]];
                if (bone == (int)RiderSocket.HandLeft || bone == (int)RiderSocket.HandRight) count++;
            }
            return count;
        }

        [Test]
        public void Scrooge_HasHisCapeOnHim_HisCaneInHisHand_AndHoldsHisHat()
        {
            GhostFigure figure = GhostFigure.Build(RiderLook.Scrooge, HatStyle.OutfitsOwn);
            Assert.IsTrue(figure.HoldsHat);
            float behind = 0f, along = 0f;
            for (int i = 0; i < figure.Positions.Count; i++)
            {
                if (figure.Bones[i] == (int)RiderSocket.Torso) behind = Math.Min(behind, figure.Positions[i].Z);
                if (figure.Bones[i] == (int)RiderSocket.HandRight) along = Math.Max(along, figure.Positions[i].Length);
            }
            Assert.Less(behind, -0.4f, "it streams out behind him");
            Assert.Greater(along, 0.6f, "the cane");
            Assert.IsFalse(GhostFigure.Build(RiderLook.YuleGrump, HatStyle.OutfitsOwn).HoldsHat);
        }

        [Test]
        public void Hat_IsTheOutfitsOwn_WhereItTakesNoOther()
        {
            foreach (RiderLook look in Enum.GetValues(typeof(RiderLook)))
            {
                RiderOutfitArt outfit = RiderGearArt.Outfit(look, ArtColor.Black, ArtColor.Black);
                Assert.AreEqual(outfit.TakesHat ? HatStyle.Slouch : HatStyle.OutfitsOwn, GhostFigure.HatOf(look, HatStyle.Slouch));
                Assert.AreEqual(outfit.OwnHat, GhostFigure.HatOf(look, HatStyle.OutfitsOwn));
            }
            Assert.AreEqual(HatStyle.OutfitsOwn, GhostFigure.HatOf(RiderLook.ToySoldier, HatStyle.Helmet));
        }
    }
}
