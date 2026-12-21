using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The models the Art kit builds: sound geometry, the right way out, and the sizes the
    /// prefabs' colliders and grind lines expect.
    /// </summary>
    [TestFixture]
    public class ArtLibraryTests
    {
        private static IEnumerable<ArtKind> Kinds()
        {
            foreach (ArtKind kind in Enum.GetValues(typeof(ArtKind))) yield return kind;
        }

        private static IEnumerable<ArtModel> AllModels()
        {
            foreach (ArtKind kind in Kinds())
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    yield return ArtLibrary.Build(kind, variant);
                }
            }
        }

        /// <summary>Volume enclosed by a part's triangles; positive when they all face outward.</summary>
        private static float Volume(ArtPart part)
        {
            double volume = 0.0;
            for (int i = 0; i < part.Vertices.Count; i += 3)
            {
                Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                volume += Vec3.Dot(a, Vec3.Cross(b, c)) / 6.0;
            }
            return (float)volume;
        }

        [Test]
        public void KindOrder_IsWhatThePrefabsStore()
        {
            // ModelArt serializes the kind as a number: new kinds go on the end
            Assert.AreEqual(0, (int)ArtKind.Pine);
            Assert.AreEqual(1, (int)ArtKind.Birch);
            Assert.AreEqual(2, (int)ArtKind.DeadTree);
            Assert.AreEqual(3, (int)ArtKind.FallenLog);
            Assert.AreEqual(4, (int)ArtKind.Rock);
            Assert.AreEqual(5, (int)ArtKind.RockLarge);
            Assert.AreEqual(6, (int)ArtKind.Coin);
            Assert.AreEqual(7, (int)ArtKind.Nitro);
            Assert.AreEqual(8, (int)ArtKind.GoldenBoard);
            Assert.AreEqual(9, (int)ArtKind.Repellent);
            Assert.AreEqual(10, (int)ArtKind.FenceRail);
            Assert.AreEqual(11, (int)ArtKind.PipeRail);
            Assert.AreEqual(12, (int)ArtKind.MetalRail);
            Assert.AreEqual(13, (int)ArtKind.ChairliftTower);
            Assert.AreEqual(14, (int)ArtKind.ChairliftChair);
            Assert.AreEqual(15, (int)ArtKind.SasquatchHead);
            Assert.AreEqual(16, (int)ArtKind.SasquatchMane);
            Assert.AreEqual(17, (int)ArtKind.SasquatchClaws);
        }

        [Test]
        public void EveryModel_IsSoundGeometry()
        {
            int models = 0;
            foreach (ArtModel model in AllModels())
            {
                models++;
                Assert.Greater(model.TriangleCount, 0, model.Name);
                Assert.Less(model.TriangleCount, 2500, model.Name + " is cheap enough to scatter by the hundred");
                Assert.LessOrEqual(model.Parts.Count, 8, model.Name + ": each part is a draw call");

                foreach (ArtPart part in model.Parts)
                {
                    string where = model.Name + "/" + part.Name;
                    Assert.AreEqual(0, part.Vertices.Count % 3, where);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);
                    Assert.IsFalse(string.IsNullOrEmpty(part.Name), where);

                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 n = part.Normals[i];

                        Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                        Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                        // Unity draws a triangle from the side cross(b - a, c - a) points to: the
                        // stored normal has to be that side, or the face is lit from behind
                        Vec3 face = Vec3.Cross(b - a, c - a);
                        Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                        Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");
                    }

                    Assert.GreaterOrEqual(part.Smoothness, 0f, where);
                    Assert.LessOrEqual(part.Smoothness, 1f, where);
                    Assert.GreaterOrEqual(part.Metallic, 0f, where);
                    Assert.LessOrEqual(part.Metallic, 1f, where);
                }
            }
            Assert.Greater(models, 20);
        }

        [Test]
        public void Build_IsTheSameEveryTime_AndWrapsTheVariant()
        {
            foreach (ArtKind kind in Kinds())
            {
                int count = ArtLibrary.VariantCount(kind);
                Assert.GreaterOrEqual(count, 1, kind.ToString());

                ArtModel first = ArtLibrary.Build(kind, 0);
                ArtModel again = ArtLibrary.Build(kind, 0);
                ArtModel wrapped = ArtLibrary.Build(kind, count);
                ArtModel negative = ArtLibrary.Build(kind, -count);

                Assert.AreEqual(first.TriangleCount, again.TriangleCount, kind.ToString());
                Assert.AreEqual(first.TriangleCount, wrapped.TriangleCount, kind.ToString());
                Assert.AreEqual(first.TriangleCount, negative.TriangleCount, kind.ToString());
                for (int p = 0; p < first.Parts.Count; p++)
                {
                    for (int i = 0; i < first.Parts[p].Vertices.Count; i++)
                    {
                        Vec3 a = first.Parts[p].Vertices[i], b = again.Parts[p].Vertices[i];
                        Assert.IsTrue(a.X == b.X && a.Y == b.Y && a.Z == b.Z, kind + " vertex " + i);
                    }
                }
            }
        }

        [Test]
        public void Variants_OfAKindLookDifferent()
        {
            foreach (ArtKind kind in new[] { ArtKind.Pine, ArtKind.Birch, ArtKind.DeadTree, ArtKind.Rock, ArtKind.RockLarge })
            {
                var seen = new HashSet<string>();
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++)
                {
                    ArtModel model = ArtLibrary.Build(kind, variant);
                    model.Bounds(out Vec3 min, out Vec3 max);
                    seen.Add(model.TriangleCount + ":" + (max.Y - min.Y).ToString("F2") + ":" + (max.X - min.X).ToString("F2"));
                }
                Assert.AreEqual(ArtLibrary.VariantCount(kind), seen.Count, kind.ToString());
            }
        }

        [Test]
        public void VariantAt_IsStableAndUsesEveryVariant()
        {
            foreach (ArtKind kind in Kinds())
            {
                int count = ArtLibrary.VariantCount(kind);
                var used = new HashSet<int>();
                for (float x = -300f; x < 300f; x += 13.7f)
                {
                    for (float z = 0f; z < 3000f; z += 91.3f)
                    {
                        int variant = ArtLibrary.VariantAt(kind, x, z);
                        Assert.GreaterOrEqual(variant, 0);
                        Assert.Less(variant, count);
                        Assert.AreEqual(variant, ArtLibrary.VariantAt(kind, x, z), "the same spot always gets the same model");
                        used.Add(variant);
                    }
                }
                Assert.AreEqual(count, used.Count, kind + ": every variant turns up on the mountain");
            }

            // Nonsense positions still give a valid answer
            Assert.DoesNotThrow(() => ArtLibrary.VariantAt(ArtKind.Pine, float.NaN, float.PositiveInfinity));
            Assert.Less(ArtLibrary.VariantAt(ArtKind.Pine, float.NaN, float.PositiveInfinity), ArtLibrary.VariantCount(ArtKind.Pine));
        }

        [Test]
        public void Trees_StandOnTheGroundAtTheSizeOfTheirPrefabs()
        {
            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.Pine); variant++)
            {
                ArtLibrary.Build(ArtKind.Pine, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(0f, min.Y, 0.35f, "pine " + variant + " base");
                Assert.Greater(max.Y, 7f, "pine " + variant);
                Assert.Less(max.Y, 10.6f, "pine " + variant);
                Assert.Less(Math.Max(max.X, -min.X), 2.6f, "pine " + variant + " spread");
            }

            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.Birch); variant++)
            {
                ArtLibrary.Build(ArtKind.Birch, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(0f, min.Y, 0.05f);
                Assert.Greater(max.Y, 5.4f);
                Assert.Less(max.Y, 7.8f);
            }

            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.DeadTree); variant++)
            {
                ArtLibrary.Build(ArtKind.DeadTree, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(0f, min.Y, 0.05f);
                Assert.Greater(max.Y, 3.4f);
                Assert.Less(max.Y, 5.4f);
            }
        }

        [Test]
        public void GrindSurfaces_KeepTheirLines()
        {
            // The rider grinds these; the collider or trigger that carries them is on the prefab.
            // Nothing drawn may stand above the line the board rides, or far short of it.
            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.FallenLog); variant++)
            {
                ArtLibrary.Build(ArtKind.FallenLog, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.LessOrEqual(max.Y, 0.6f, "log top (the grind trigger sits at 0.6 m)");
                Assert.GreaterOrEqual(max.Y, 0.5f);
                Assert.AreEqual(8f, max.Z - min.Z, 0.1f, "log length");
                Assert.Less(max.X - min.X, 2f);
            }

            // The scattered rails (RailArt at pitch 0): the line from z 0 to Length at Top, a ride-on
            // ramp EntryRamp before it, and posts sunk 0.9 m into the snow
            ArtLibrary.Build(ArtKind.FenceRail, 0).Bounds(out Vec3 fenceMin, out Vec3 fenceMax);
            Assert.AreEqual(1.05f, fenceMax.Y, 0.02f, "fence top rail");
            Assert.AreEqual(12f + 2.5f, fenceMax.Z - fenceMin.Z, 0.3f, "fence and its ramp");
            Assert.LessOrEqual(fenceMin.Y, -0.85f, "fence posts sunk");

            ArtLibrary.Build(ArtKind.PipeRail, 0).Bounds(out Vec3 pipeMin, out Vec3 pipeMax);
            Assert.AreEqual(0.90f, pipeMax.Y, 0.02f, "pipe top");
            Assert.AreEqual(20f + 2.5f, pipeMax.Z - pipeMin.Z, 0.3f, "pipe and its ramp");
            Assert.LessOrEqual(pipeMin.Y, -0.85f, "pipe legs sunk");

            ArtLibrary.Build(ArtKind.MetalRail, 0).Bounds(out Vec3 railMin, out Vec3 railMax);
            Assert.AreEqual(0.60f, railMax.Y, 0.02f, "metal rail top");
            Assert.AreEqual(16f + 2.0f, railMax.Z - railMin.Z, 0.3f, "metal rail and its ramp");
            Assert.LessOrEqual(railMin.Y, -0.85f, "metal legs sunk");
        }

        [Test]
        public void Pickups_FitInsideTheirTriggers()
        {
            ArtLibrary.Build(ArtKind.Coin, 0).Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(0.5f, (min.Y + max.Y) * 0.5f, 0.01f, "coin centre");
            Assert.AreEqual(0.5f, max.Y - min.Y, 0.02f, "coin diameter");
            Assert.Less(max.Z - min.Z, 0.15f, "coin thickness: it faces along Z");

            foreach (ArtKind kind in new[] { ArtKind.Nitro, ArtKind.GoldenBoard, ArtKind.Repellent })
            {
                ArtLibrary.Build(kind, 0).Bounds(out min, out max);
                Assert.Greater(min.Y, -0.05f, kind + " clears the snow");
                Assert.Less(max.Y, 1.35f, kind.ToString());
                Assert.Less(Math.Max(Math.Max(max.X, -min.X), Math.Max(max.Z, -min.Z)), 0.8f, kind + " stays within its trigger");
            }
        }

        [Test]
        public void Rocks_MatchTheirColliders()
        {
            // The prefab's collider is a half-unit sphere; a little snow or a chip may sit outside it
            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.Rock); variant++)
            {
                ArtLibrary.Build(ArtKind.Rock, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.Less(Math.Max(Math.Max(max.X, -min.X), Math.Max(max.Z, -min.Z)), 0.75f, "rock " + variant);
                Assert.Greater(max.Y, 0.4f, "rock " + variant + " stands proud of the snow");
                Assert.Less(max.Y, 1.15f, "rock " + variant);
            }
            for (int variant = 0; variant < ArtLibrary.VariantCount(ArtKind.RockLarge); variant++)
            {
                ArtLibrary.Build(ArtKind.RockLarge, variant).Bounds(out Vec3 min, out Vec3 max);
                Assert.Less(Math.Max(Math.Max(max.X, -min.X), Math.Max(max.Z, -min.Z)), 0.85f, "large rock " + variant);
                Assert.Greater(max.Y, 0.45f);
            }
        }

        #region ModelBuilder

        [Test]
        public void Solids_FaceOutward_AndHaveTheirVolume()
        {
            ArtModel box = new ModelBuilder("box").Paint("p", new ArtColor(1f, 1f, 1f)).Box(2f, 3f, 4f).Build();
            Assert.AreEqual(12, box.TriangleCount);
            Assert.AreEqual(24f, Volume(box.Parts[0]), 0.001f);

            ArtModel tube = new ModelBuilder("tube").Paint("p", new ArtColor(1f, 1f, 1f)).Cone(1f, 1f, 2f, 32).Build();
            Assert.AreEqual(MathF.PI * 2f, Volume(tube.Parts[0]), 0.06f, "a 32-sided prism is nearly a cylinder");

            ArtModel cone = new ModelBuilder("cone").Paint("p", new ArtColor(1f, 1f, 1f)).Cone(1f, 0f, 3f, 32).Build();
            Assert.AreEqual(MathF.PI, Volume(cone.Parts[0]), 0.05f);
            Assert.AreEqual(64, cone.TriangleCount, "a cone has one side triangle and one cap triangle per side");

            ArtModel ball = new ModelBuilder("ball").Paint("p", new ArtColor(1f, 1f, 1f)).Ball(1f, 3).Build();
            Assert.AreEqual(4f / 3f * MathF.PI, Volume(ball.Parts[0]), 0.08f);
            Assert.AreEqual(20 * 64, ball.TriangleCount);

            ArtModel wedge = new ModelBuilder("wedge").Paint("p", new ArtColor(1f, 1f, 1f)).TaperedBox(2f, 2f, 3f, 0f, 0f).Build();
            Assert.AreEqual(4f, Volume(wedge.Parts[0]), 0.001f, "a pyramid: a third of base times height");
        }

        [Test]
        public void Transforms_MoveTurnAndScaleWhatFollows()
        {
            var b = new ModelBuilder("t");
            b.Paint("p", new ArtColor(1f, 1f, 1f));
            b.Push().Translate(10f, 0f, 0f).Scale(2f, 1f, 1f).Box(1f, 1f, 1f).Pop();
            b.Build().Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(9f, min.X, 0.0001f);
            Assert.AreEqual(11f, max.X, 0.0001f);
            Assert.AreEqual(0.5f, max.Y, 0.0001f);

            // Unity's turn directions: +Y turns forward (+Z) toward the right (+X); +X pitches it down
            var yaw = new ModelBuilder("yaw");
            yaw.Paint("p", new ArtColor(1f, 1f, 1f)).RotateY(90f).Translate(0f, 0f, 5f).Box(0.2f, 0.2f, 0.2f);
            yaw.Build().Bounds(out min, out max);
            Assert.AreEqual(5f, (min.X + max.X) * 0.5f, 0.001f);
            Assert.AreEqual(0f, (min.Z + max.Z) * 0.5f, 0.001f);

            var pitch = new ModelBuilder("pitch");
            pitch.Paint("p", new ArtColor(1f, 1f, 1f)).RotateX(90f).Translate(0f, 0f, 5f).Box(0.2f, 0.2f, 0.2f);
            pitch.Build().Bounds(out min, out max);
            Assert.AreEqual(-5f, (min.Y + max.Y) * 0.5f, 0.001f);

            // Pop restores: this box is back at the origin
            b.Box(1f, 1f, 1f);
            b.Build().Bounds(out min, out max);
            Assert.AreEqual(-0.5f, min.X, 0.0001f);
        }

        [Test]
        public void AMirroredSolid_StillFacesOutward()
        {
            ArtModel mirrored = new ModelBuilder("m").Paint("p", new ArtColor(1f, 1f, 1f)).Scale(-1f, 1f, 1f).Box(1f, 2f, 3f).Build();
            Assert.AreEqual(6f, Volume(mirrored.Parts[0]), 0.001f);
        }

        [Test]
        public void Paint_GroupsSolidsBySurface()
        {
            var b = new ModelBuilder("p");
            b.Paint("red", new ArtColor(1f, 0f, 0f)).Box(1f, 1f, 1f);
            b.Paint("blue", new ArtColor(0f, 0f, 1f)).Box(1f, 1f, 1f);
            b.Paint("red", new ArtColor(0f, 1f, 0f)).Box(1f, 1f, 1f);   // the name wins: still the red part

            ArtModel model = b.Build();
            Assert.AreEqual(2, model.Parts.Count);
            Assert.AreEqual(24, model.Parts[0].TriangleCount);
            Assert.AreEqual(1f, model.Parts[0].Color.R);
            Assert.AreEqual(12, model.Parts[1].TriangleCount);
        }

        [Test]
        public void DegenerateInput_AddsNothing()
        {
            var b = new ModelBuilder("d");
            b.Paint("p", new ArtColor(1f, 1f, 1f));
            b.Tube(Vec3.Zero, Vec3.Zero, 1f, 1f, 8);
            b.Triangle(Vec3.Zero, Vec3.Zero, new Vec3(1f, 0f, 0f), Vec3.Up);
            Assert.AreEqual(0, b.Build().TriangleCount);

            Assert.IsFalse(b.Build().Bounds(out Vec3 min, out Vec3 max));
            Assert.AreEqual(0f, min.X + max.X);
        }

        #endregion

        #region The Sasquatch's face, mane and claws

        private static ArtPart PartNamed(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        [Test]
        public void SasquatchHead_HasAFace_AndTheEyesLookOutOfIt()
        {
            ArtModel head = ArtLibrary.Build(ArtKind.SasquatchHead, 0);

            foreach (string name in new[] { SasquatchArt.FurPart, "Face", "Mouth", "Teeth" })
            {
                ArtPart part = PartNamed(head, name);
                Assert.IsNotNull(part, name);
                Assert.Greater(part.TriangleCount, 0, name);
            }

            // The eyes are balls the animator places; nothing of the face may stand in front of
            // them, and the brow must be above them, not across them
            float eyeFront = SasquatchArt.EyeZ + SasquatchArt.EyeRadius;
            foreach (ArtPart part in head.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    bool level = Math.Abs(v.Y - SasquatchArt.EyeY) < SasquatchArt.EyeRadius;
                    bool inLine = Math.Abs(Math.Abs(v.X) - SasquatchArt.EyeX) < SasquatchArt.EyeRadius;
                    if (level && inLine) Assert.Less(v.Z, eyeFront - 0.02f, part.Name + " covers an eye");
                }
            }

            // It is a head's worth of detail: it stays near the ball it is on
            head.Bounds(out Vec3 min, out Vec3 max);
            Assert.That(min.X, Is.InRange(-0.6f, -0.3f));
            Assert.That(max.X, Is.InRange(0.3f, 0.6f));
            Assert.That(max.Y, Is.InRange(0.5f, 0.75f), "the crown stands above the skull");
            Assert.That(min.Y, Is.InRange(-0.75f, -0.4f), "the beard hangs below it");
            Assert.That(max.Z, Is.InRange(0.55f, 0.7f), "the muzzle is the foremost thing");
            Assert.Greater(min.Z, -0.5f);

            // The fangs point down from the top lip, in front of the mouth
            ArtPart teeth = PartNamed(head, "Teeth");
            ArtPart mouth = PartNamed(head, "Mouth");
            float teethFront = float.MinValue, mouthFront = float.MinValue;
            foreach (Vec3 v in teeth.Vertices) teethFront = Math.Max(teethFront, v.Z);
            foreach (Vec3 v in mouth.Vertices) mouthFront = Math.Max(mouthFront, v.Z);
            Assert.Greater(teethFront, mouthFront, "teeth are in front of the dark of the mouth");
        }

        [Test]
        public void SasquatchMane_IsAllFur_AndKeepsToTheBackAndShoulders()
        {
            ArtModel mane = ArtLibrary.Build(ArtKind.SasquatchMane, 0);

            Assert.AreEqual(1, mane.Parts.Count);
            Assert.AreEqual(SasquatchArt.FurPart, mane.Parts[0].Name);

            mane.Bounds(out Vec3 min, out Vec3 max);
            Assert.Less(min.Z, -0.6f, "it stands out behind the back");
            Assert.Less(max.Z, 0.35f, "and leaves the chest alone");
            Assert.Greater(max.X, 0.6f, "it widens the shoulders");
            Assert.Less(min.X, -0.6f);
            Assert.That(max.Y, Is.InRange(0.8f, 1.15f), "it does not bury the head");
        }

        [Test]
        public void SasquatchClaws_AreAHandsAndAFoots()
        {
            Assert.AreEqual(2, ArtLibrary.VariantCount(ArtKind.SasquatchClaws));

            ArtModel hand = ArtLibrary.Build(ArtKind.SasquatchClaws, 0);
            ArtModel foot = ArtLibrary.Build(ArtKind.SasquatchClaws, 1);
            Assert.AreNotEqual(hand.TriangleCount, foot.TriangleCount);

            // A hand's hang below the fist and reach forward of it
            hand.Bounds(out Vec3 handMin, out Vec3 handMax);
            Assert.Less(handMin.Y, -0.55f);
            Assert.Greater(handMax.Z, 0.5f);
            Assert.Less(handMax.Y, 0f, "none stick up through the hand");

            // A foot's come out of its front, low
            foot.Bounds(out Vec3 footMin, out Vec3 footMax);
            Assert.Greater(footMax.Z, 0.62f);
            Assert.Greater(footMin.Z, 0.3f);
            Assert.Less(footMax.Y, 0.25f);
        }

        #endregion
    }
}
