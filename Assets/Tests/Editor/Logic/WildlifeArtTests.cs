using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The elk, the bear and the fox as toys: one model per bone built in that bone's own space,
    /// a few flat-shaded surfaces with one finish each, legs that run joint to joint down to
    /// paws that stand on their soles, the colours each animal is known by (a pale rump, a
    /// tagged bear's orange collar that glows a little, a white coat with dark eyes and nose), only those dark bits
    /// left when it takes on the snow, a bull's antler sets, and the same models every time.
    /// </summary>
    [TestFixture]
    public class WildlifeArtTests
    {
        private static readonly CritterKind[] Kinds = { CritterKind.ElkBull, CritterKind.ElkCow, CritterKind.Bear, CritterKind.Fox, CritterKind.Reindeer, CritterKind.Moose, CritterKind.Dog };

        private static readonly ArtColor Snow = new ArtColor(0.95f, 0.97f, 1f);

        private static IEnumerable<ArtModel[]> Bodies(CritterKind kind)
        {
            for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
            {
                yield return WildlifeArt.BuildBody(kind, variant);
            }
        }

        // Every part of a body with a given name, all bones
        private static List<ArtPart> Parts(ArtModel[] body, string name)
        {
            var parts = new List<ArtPart>();
            foreach (ArtModel model in body)
            {
                foreach (ArtPart part in model.Parts)
                {
                    if (part.Name == name && part.Vertices.Count > 0) parts.Add(part);
                }
            }
            return parts;
        }

        private static float Luminance(ArtColor c)
        {
            return 0.2126f * c.R + 0.7152f * c.G + 0.0722f * c.B;
        }

        [Test]
        public void EveryAnimal_IsAFewSurfaces_WithOneFinishEach()
        {
            foreach (CritterKind kind in Kinds)
            {
                foreach (ArtModel[] body in Bodies(kind))
                {
                    Assert.AreEqual(CritterRig.BoneCount, body.Length, kind.ToString());

                    var finishes = new Dictionary<string, ArtPart>();
                    foreach (ArtModel model in body)
                    {
                        foreach (ArtPart part in model.Parts)
                        {
                            if (part.Vertices.Count == 0) continue;
                            if (!finishes.TryGetValue(part.Name, out ArtPart first))
                            {
                                finishes.Add(part.Name, part);
                                continue;
                            }

                            string what = kind + " " + part.Name;
                            Assert.AreEqual(first.Color.R, part.Color.R, 1e-6f, what);
                            Assert.AreEqual(first.Color.G, part.Color.G, 1e-6f, what);
                            Assert.AreEqual(first.Color.B, part.Color.B, 1e-6f, what);
                            Assert.AreEqual(first.Emission.R, part.Emission.R, 1e-6f, what);
                            Assert.AreEqual(first.Emission.G, part.Emission.G, 1e-6f, what);
                            Assert.AreEqual(first.Emission.B, part.Emission.B, 1e-6f, what);
                            Assert.AreEqual(first.Smoothness, part.Smoothness, 1e-6f, what);
                            Assert.AreEqual(first.Metallic, part.Metallic, 1e-6f, what);
                        }
                    }

                    Assert.That(finishes.Count, Is.InRange(2, WildlifeArt.MaxParts), kind + ": one material per surface");
                    Assert.IsTrue(finishes.ContainsKey(WildlifeArt.CoatPart(kind)), kind + " has a coat");
                    Assert.IsTrue(finishes.ContainsKey(WildlifeArt.DarkPart), kind + " has dark eyes and nose");
                }
            }
        }

        [Test]
        public void Models_AreSoundFlatShadedSolids_NearTheirBones()
        {
            foreach (CritterKind kind in Kinds)
            {
                foreach (ArtModel[] body in Bodies(kind))
                {
                    foreach (ArtModel model in body)
                    {
                        foreach (ArtPart part in model.Parts)
                        {
                            string where = model.Name + "/" + part.Name;
                            Assert.AreEqual(0, part.Vertices.Count % 3, where);
                            Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);

                            for (int i = 0; i < part.Vertices.Count; i += 3)
                            {
                                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                                Vec3 n = part.Normals[i];
                                Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                                Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                                Vec3 face = Vec3.Cross(b - a, c - a);
                                Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                                Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");

                                // The bull's antler tips reach furthest from a joint (about 1.2 m)
                                float reach = Math.Max(a.Length, Math.Max(b.Length, c.Length));
                                Assert.Less(reach, 1.4f, where + ": geometry stays near its bone");
                            }

                            Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                            Assert.AreEqual(0f, part.Metallic, where + ": fur and hide, no metal");
                            foreach (float c in new[] { part.Color.R, part.Color.G, part.Color.B })
                            {
                                Assert.That(c, Is.InRange(0f, 1f), where);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void ATaggedBearsCollar_IsTheOnlyThingThatGlows()
        {
            foreach (CritterKind kind in Kinds)
            {
                foreach (ArtModel[] body in Bodies(kind))
                {
                    foreach (ArtModel model in body)
                    {
                        foreach (ArtPart part in model.Parts)
                        {
                            float glow = Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B));
                            string where = model.Name + "/" + part.Name;
                            Assert.That(glow, Is.InRange(0f, 0.35f), where + ": a soft glow at most (no HDR on WebGL)");
                            if (kind == CritterKind.Bear && part.Name == WildlifeArt.CollarPart)
                            {
                                // Emission 0.3 of its colour: orange, so it reads at dusk
                                Assert.AreEqual(0.3f * part.Color.R, part.Emission.R, 1e-4f, where);
                                Assert.Greater(part.Color.R, 2f * part.Color.G, where + " is orange");
                                Assert.Greater(part.Color.G, 2f * part.Color.B, where + " is orange");
                            }
                            else
                            {
                                Assert.AreEqual(0f, glow, where + " does not glow (a fox must vanish at night too)");
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void ABear_WearsNothingOnItsNeck_UntilItIsCollared()
        {
            Assert.AreEqual(2, WildlifeArt.VariantCount(CritterKind.Bear));
            ArtModel[] bare = WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.BareBear);
            ArtModel[] tagged = WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.CollaredBear);

            // As it is met: fur and nothing else round the neck, and no collar or box anywhere
            ArtModel neck = bare[(int)CritterBone.Neck];
            foreach (ArtPart part in neck.Parts)
            {
                if (part.Vertices.Count > 0) Assert.AreEqual("Fur", part.Name, "a bare neck");
            }
            Assert.AreEqual(0, Parts(bare, WildlifeArt.CollarPart).Count);
            Assert.AreEqual(0, Parts(bare, WildlifeArt.TrackerPart).Count);

            // Tagged: the band and the box, on the neck alone, and nothing else about it changes
            Assert.IsTrue(HasPart(tagged[(int)CritterBone.Neck], WildlifeArt.CollarPart));
            Assert.IsTrue(HasPart(tagged[(int)CritterBone.Neck], WildlifeArt.TrackerPart));
            Assert.AreNotEqual(neck.Name, tagged[(int)CritterBone.Neck].Name, "two necks, two names");
            for (int bone = 0; bone < tagged.Length; bone++)
            {
                if (bone == (int)CritterBone.Neck) continue;
                Assert.AreEqual(bare[bone].Name, tagged[bone].Name);
                Assert.AreEqual(bare[bone].TriangleCount, tagged[bone].TriangleCount, tagged[bone].Name);
            }

            // The band goes right round, proud of the fur it sits on
            float left = 0f, right = 0f, front = 0f, back = 0f;
            foreach (ArtPart part in tagged[(int)CritterBone.Neck].Parts)
            {
                if (part.Name != WildlifeArt.CollarPart) continue;
                foreach (Vec3 v in part.Vertices)
                {
                    left = Math.Min(left, v.X);
                    right = Math.Max(right, v.X);
                    front = Math.Max(front, v.Z);
                    back = Math.Min(back, v.Z);
                }
            }
            foreach (float reach in new[] { -left, right, front, -back }) Assert.Greater(reach, 0.25f);
        }

        [Test]
        public void TheFox_WearsWhite_WithDarkGlossyEyesAndNose()
        {
            ArtModel[] fox = WildlifeArt.BuildBody(CritterKind.Fox);
            List<ArtPart> fur = Parts(fox, WildlifeArt.CoatPart(CritterKind.Fox));
            List<ArtPart> dark = Parts(fox, WildlifeArt.DarkPart);
            Assert.Greater(fur.Count, 0);
            Assert.Greater(dark.Count, 0);

            // A white winter coat with a faint cream tint: next to the snow, a touch warmer
            ArtColor coat = fur[0].Color;
            Assert.AreEqual(Snow.R, coat.R, 0.1f, "red");
            Assert.AreEqual(Snow.G, coat.G, 0.1f, "green");
            Assert.AreEqual(Snow.B, coat.B, 0.1f, "blue");
            Assert.Greater(coat.R, coat.B, "cream, not blue-white");
            Assert.Greater(Luminance(coat), 0.9f);

            // Dark and glossy: what gives a hidden fox away
            Assert.Less(Luminance(dark[0].Color), 0.1f);
            Assert.GreaterOrEqual(dark[0].Smoothness, 0.7f);

            // ...and big enough to see: the nose at least 5 cm across, on the head
            ArtModel head = fox[(int)CritterBone.Head];
            float noseMinX = float.MaxValue, noseMaxX = float.MinValue, noseFront = float.MinValue;
            foreach (ArtPart part in head.Parts)
            {
                if (part.Name != WildlifeArt.DarkPart) continue;
                foreach (Vec3 v in part.Vertices)
                {
                    if (v.Z < 0.15f) continue;
                    noseMinX = Math.Min(noseMinX, v.X);
                    noseMaxX = Math.Max(noseMaxX, v.X);
                    noseFront = Math.Max(noseFront, v.Z);
                }
            }
            Assert.GreaterOrEqual(noseMaxX - noseMinX, 0.05f, "the nose");
            Assert.Greater(noseFront, 0.2f, "the nose is at the tip of the snout");

            // Every other animal is darker than the snow
            foreach (CritterKind kind in new[] { CritterKind.ElkBull, CritterKind.ElkCow, CritterKind.Bear })
            {
                ArtPart hide = Parts(WildlifeArt.BuildBody(kind), WildlifeArt.CoatPart(kind))[0];
                Assert.Less(Luminance(hide.Color), 0.6f, kind.ToString());
            }
        }

        [Test]
        public void TakingOnTheSnow_LeavesOnlyTheDarkEyesNoseHoovesAndClaws()
        {
            foreach (CritterKind kind in Kinds)
            {
                for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
                {
                    string what = kind + " look " + variant;
                    CritterSkin skin = CritterSkin.Build(WildlifeArt.BuildBody(kind, variant));
                    var snowy = new HashSet<int>(skin.SnowSurfaces());
                    Assert.IsTrue(snowy.Contains(skin.SurfaceIndex(WildlifeArt.CoatPart(kind))), what + ": the coat");

                    // Whatever keeps its own colour is the dark surface, which reads as eyes and a nose
                    for (int i = 0; i < skin.Surfaces.Count; i++)
                    {
                        ArtPart surface = skin.Surfaces[i];
                        Assert.AreEqual(WildlifeArt.TakesOnSnow(surface.Name), snowy.Contains(i), what + " " + surface.Name);
                        if (snowy.Contains(i)) continue;
                        Assert.AreEqual(WildlifeArt.DarkPart, surface.Name, what + " keeps its " + surface.Name);
                        Assert.Less(Luminance(surface.Color), 0.1f, what + " " + surface.Name);
                    }
                    Assert.AreEqual(skin.Surfaces.Count - 1, snowy.Count, what + ": all but the dark surface");
                }
            }

            // A bear going white takes its pale muzzle and its collar with it: no tan snout or orange band left on the snow
            CritterSkin bear = CritterSkin.Build(WildlifeArt.BuildBody(CritterKind.Bear, WildlifeArt.CollaredBear));
            var bearSnowy = new List<int>(bear.SnowSurfaces());
            foreach (string part in new[] { WildlifeArt.MuzzlePart, WildlifeArt.CollarPart, WildlifeArt.TrackerPart })
            {
                int index = bear.SurfaceIndex(part);
                Assert.GreaterOrEqual(index, 0, "the bear has its " + part);
                Assert.IsTrue(bearSnowy.Contains(index), "the bear's " + part + " takes on the snow");
            }
            Assert.IsFalse(bearSnowy.Contains(bear.SurfaceIndex(WildlifeArt.DarkPart)), "its eyes, nose and claws stay dark");
        }

        [Test]
        public void Elk_AreWarmBrown_WithAPaleRump_AndADarkerMane()
        {
            foreach (CritterKind kind in new[] { CritterKind.ElkBull, CritterKind.ElkCow })
            {
                ArtModel[] body = WildlifeArt.BuildBody(kind);
                ArtColor hide = Parts(body, "Hide")[0].Color;
                ArtColor mane = Parts(body, "Mane")[0].Color;
                ArtColor rump = Parts(body, "Rump")[0].Color;

                Assert.Greater(hide.R, hide.G, kind + ": warm");
                Assert.Greater(hide.G, hide.B, kind + ": brown");
                Assert.Less(Luminance(mane), Luminance(hide), kind + ": the mane is darker");
                Assert.Greater(Luminance(rump), Luminance(hide) + 0.25f, kind + ": the rump patch is pale");

                // The rump patch is on the hips, the mane on the neck
                Assert.IsTrue(HasPart(body[(int)CritterBone.Hips], "Rump"), kind.ToString());
                Assert.IsTrue(HasPart(body[(int)CritterBone.Neck], "Mane"), kind.ToString());
            }

            ArtColor fur = Parts(WildlifeArt.BuildBody(CritterKind.Bear), "Fur")[0].Color;
            Assert.Greater(fur.R, fur.B, "the bear is brown");
        }

        private static bool HasPart(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name && part.Vertices.Count > 0) return true;
            }
            return false;
        }

        [Test]
        public void Bulls_WearOneOfAFewAntlerSets_CowsNone()
        {
            Assert.AreEqual(WildlifeArt.AntlerSets, WildlifeArt.VariantCount(CritterKind.ElkBull));
            Assert.That(WildlifeArt.AntlerSets, Is.InRange(2, 3));
            foreach (CritterKind kind in new[] { CritterKind.ElkCow, CritterKind.Fox })
            {
                Assert.AreEqual(1, WildlifeArt.VariantCount(kind), kind.ToString());
                Assert.AreEqual(0, WildlifeArt.Variant(kind, 12345), kind.ToString());
            }

            // Any seed picks a set, negative ones included, the same seed the same set
            for (int seed = -7; seed <= 7; seed++)
            {
                int variant = WildlifeArt.Variant(CritterKind.ElkBull, seed);
                Assert.That(variant, Is.InRange(0, WildlifeArt.AntlerSets - 1), "seed " + seed);
                Assert.AreEqual(variant, WildlifeArt.Variant(CritterKind.ElkBull, seed), "seed " + seed);
            }
            Assert.That(WildlifeArt.Variant(CritterKind.ElkBull, int.MinValue), Is.InRange(0, WildlifeArt.AntlerSets - 1));

            // Each set is its own shape; only the head changes
            CritterShape bull = CritterRig.Shape(CritterKind.ElkBull);
            var spans = new HashSet<float>();
            var names = new HashSet<string>();
            for (int variant = 0; variant < WildlifeArt.AntlerSets; variant++)
            {
                ArtModel head = WildlifeArt.BuildBone(CritterKind.ElkBull, variant, CritterBone.Head);
                Assert.IsTrue(HasPart(head, WildlifeArt.AntlerPart), "set " + variant);
                Assert.IsTrue(head.Bounds(out Vec3 min, out Vec3 max));
                Assert.IsTrue(spans.Add((float)Math.Round(max.X - min.X, 3)), "set " + variant + " is the same width as another");
                Assert.AreEqual(bull.HeadTop, max.Y, 0.2f, "set " + variant + ": the top of the head the game puts words over");
                Assert.IsTrue(names.Add(head.Name), "set " + variant + " has its own name");
            }
            Assert.AreEqual(WildlifeArt.BuildBone(CritterKind.ElkBull, 0, CritterBone.Chest).TriangleCount,
                WildlifeArt.BuildBone(CritterKind.ElkBull, 2, CritterBone.Chest).TriangleCount);

            ArtModel cowHead = WildlifeArt.BuildBone(CritterKind.ElkCow, 0, CritterBone.Head);
            Assert.IsFalse(HasPart(cowHead, WildlifeArt.AntlerPart), "cows have no antlers");
            Assert.IsTrue(cowHead.Bounds(out _, out Vec3 cowTop));
            Assert.AreEqual(CritterRig.Shape(CritterKind.ElkCow).HeadTop, cowTop.Y, 0.05f, "a cow's head tops out at her ears");
        }

        [Test]
        public void TheMoose_IsDarkAndHumped_WithPalmsOrWithout()
        {
            Assert.AreEqual(WildlifeArt.MooseLooks, WildlifeArt.VariantCount(CritterKind.Moose));
            ArtModel[] elk = WildlifeArt.BuildBody(CritterKind.ElkBull);
            var spans = new HashSet<float>();
            for (int look = 0; look < WildlifeArt.MooseLooks; look++)
            {
                ArtModel[] body = WildlifeArt.BuildBody(CritterKind.Moose, look);
                ArtColor hide = Parts(body, "Hide")[0].Color;
                Assert.Greater(hide.R, hide.G, "warm");
                Assert.Greater(hide.G, hide.B, "brown");
                Assert.Less(Luminance(hide), 0.6f * Luminance(Parts(elk, "Hide")[0].Color), "much darker than an elk: that is how it is told from one far off");
                Assert.Greater(Luminance(Parts(body, "Stocking")[0].Color), Luminance(hide) + 0.1f, "pale legs");

                ArtModel head = body[(int)CritterBone.Head];
                Assert.AreEqual(look != WildlifeArt.MooseCow, HasPart(head, WildlifeArt.AntlerPart), "look " + look);
                Assert.IsTrue(head.Bounds(out Vec3 min, out Vec3 max));
                Assert.IsTrue(spans.Add((float)Math.Round(max.X - min.X, 3)), "look " + look + " is as wide as another");
            }

            // The full palms are the widest thing on the slope's animals, and flat ones: they lie, they do not stand like an elk's
            ArtModel bull = WildlifeArt.BuildBone(CritterKind.Moose, 0, CritterBone.Head), stag = WildlifeArt.BuildBone(CritterKind.ElkBull, 0, CritterBone.Head);
            Assert.IsTrue(bull.Bounds(out Vec3 low, out Vec3 high));
            Assert.IsTrue(stag.Bounds(out Vec3 stagLow, out Vec3 stagHigh));
            Assert.Greater(high.X - low.X, 1.3f * (stagHigh.X - stagLow.X), "wider than an elk's");
            Assert.Greater((high.X - low.X) / high.Y, 1.5f * (stagHigh.X - stagLow.X) / stagHigh.Y, "and flatter");
        }

        [Test]
        public void Legs_RunJointToJoint_DownToPawsThatStandOnTheirSoles()
        {
            foreach (CritterKind kind in Kinds)
            {
                CritterShape s = CritterRig.Shape(kind);
                ArtModel[] body = WildlifeArt.BuildBody(kind);
                for (int leg = 0; leg < CritterRig.LegCount; leg++)
                {
                    string what = kind + " leg " + leg;
                    ArtModel upper = body[(int)CritterRig.Upper(leg)];
                    ArtModel lower = body[(int)CritterRig.Lower(leg)];
                    ArtModel paw = body[(int)CritterRig.Paw(leg)];

                    // The upper leg runs from its socket to the knee
                    Assert.IsTrue(upper.Bounds(out Vec3 min, out Vec3 max), what);
                    Assert.AreEqual(s.Upper(leg), max.Y, 0.02f, what + ": the upper leg reaches the knee");
                    Assert.LessOrEqual(min.Y, 0.001f, what);

                    // The lower leg runs from the knee toward the sole and stops short of it
                    Assert.IsTrue(lower.Bounds(out min, out max), what);
                    Assert.That(max.Y, Is.InRange(s.Lower(leg) - 0.12f * s.Scale, s.Lower(leg)), what + ": the lower leg ends in its paw");

                    // The paw stands on its sole, its joint, reaching toe, heel and width as the rig says
                    Assert.IsTrue(paw.Bounds(out min, out max), what);
                    Assert.AreEqual(0f, max.Y, 0.005f, what + ": the sole is at the paw's joint");
                    Assert.Less(min.Y, -0.02f, what + ": the paw has some height");
                    Assert.AreEqual(s.PawToe, max.Z, 0.01f, what + ": toe");
                    Assert.AreEqual(-s.PawHeel, min.Z, 0.01f, what + ": heel");
                    Assert.AreEqual(s.PawWidth, max.X - min.X, 0.01f, what + ": width");
                    Assert.IsTrue(FlatSole(paw), what + ": the sole is a flat face");
                }

                // The tail is as thick as the rig says: where it rests on the snow
                for (int i = 0; i < CritterRig.TailBones; i++)
                {
                    ArtModel tail = body[(int)CritterRig.Tail(i)];
                    if (s.TailLength(i) <= 0f)
                    {
                        // An animal with ears that move has them on the bones its short tail leaves over
                        if (s.EarLength > 0f)
                        {
                            Assert.IsTrue(tail.Bounds(out _, out Vec3 ear), kind + " ear " + i);
                            Assert.AreEqual(s.EarLength, ear.Y, 0.06f, kind + " ear " + i + " length");
                            continue;
                        }
                        Assert.AreEqual(0, tail.TriangleCount, kind + " tail " + i);
                        continue;
                    }
                    Assert.IsTrue(tail.Bounds(out Vec3 min, out Vec3 max), kind + " tail " + i);
                    Assert.AreEqual(s.TailRadius, Math.Max(max.X, -min.X), 0.02f, kind + " tail " + i + " thickness");
                    Assert.AreEqual(s.TailLength(i), max.Y, 0.06f, kind + " tail " + i + " length");
                }
            }
        }

        // Some triangles lie in the plane y = 0 facing down along +Y (the bone's down): the sole
        private static bool FlatSole(ArtModel model)
        {
            foreach (ArtPart part in model.Parts)
            {
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    if (Math.Abs(part.Vertices[i].Y) < 1e-4f && Math.Abs(part.Vertices[i + 1].Y) < 1e-4f
                        && Math.Abs(part.Vertices[i + 2].Y) < 1e-4f && part.Normals[i].Y > 0.99f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        [Test]
        public void Models_AreTheSameEveryTime()
        {
            foreach (CritterKind kind in Kinds)
            {
                for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
                {
                    ArtModel[] a = WildlifeArt.BuildBody(kind, variant);
                    ArtModel[] b = WildlifeArt.BuildBody(kind, variant);
                    for (int bone = 0; bone < a.Length; bone++)
                    {
                        string what = kind + " " + variant + " " + (CritterBone)bone;
                        Assert.AreEqual(a[bone].Name, b[bone].Name, what);
                        Assert.AreEqual(a[bone].Parts.Count, b[bone].Parts.Count, what);
                        for (int p = 0; p < a[bone].Parts.Count; p++)
                        {
                            List<Vec3> va = a[bone].Parts[p].Vertices, vb = b[bone].Parts[p].Vertices;
                            Assert.AreEqual(va.Count, vb.Count, what);
                            int differ = 0;
                            for (int v = 0; v < va.Count; v++)
                            {
                                if (va[v].X != vb[v].X || va[v].Y != vb[v].Y || va[v].Z != vb[v].Z) differ++;
                            }
                            Assert.AreEqual(0, differ, what);
                        }
                    }
                }
            }

            // The same seed picks the same look, and the look's models come out the same
            int seed = 987654321;
            Assert.AreEqual(WildlifeArt.Variant(CritterKind.ElkBull, seed), WildlifeArt.Variant(CritterKind.ElkBull, seed));
            Assert.AreEqual(WildlifeArt.BuildBone(CritterKind.ElkBull, seed, CritterBone.Head).TriangleCount,
                WildlifeArt.BuildBone(CritterKind.ElkBull, WildlifeArt.Variant(CritterKind.ElkBull, seed), CritterBone.Head).TriangleCount);
        }
    }
}
