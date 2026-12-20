using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The ground items' models (OutcropArt, MarginWoodArt, RailFenceArt): sound geometry, the
    /// tree art's own wood colours (so they share its materials), outcrops that cost what the
    /// vegetation brief says, low wood with boxes that fit it, and fences whose rails run from
    /// post to post. And the chunk models GroundItemsLayout stamps them into stay sound.
    /// </summary>
    [TestFixture]
    public class GroundItemsArtTests
    {
        private const float ChunkSize = 256f;

        private static IEnumerable<ArtModel> AllModels()
        {
            for (int i = 0; i < OutcropArt.Variants; i++)
            {
                OutcropArt.Outcrop outcrop = OutcropArt.Get(i);
                foreach (OutcropArt.Piece piece in outcrop.Boulders) yield return piece.Model;
                foreach (OutcropArt.Piece piece in outcrop.Clumps) yield return piece.Model;
                yield return outcrop.Skirt;
            }
            for (int i = 0; i < MarginWoodArt.StumpVariants; i++) yield return MarginWoodArt.GetStump(i).Model;
            for (int i = 0; i < MarginWoodArt.LogVariants; i++) yield return MarginWoodArt.GetLog(i).Model;
            yield return RailFenceArt.Span();
            yield return RailFenceArt.LonePost();
        }

        private static void AssertSound(ArtModel model, string where)
        {
            Assert.Greater(model.TriangleCount, 0, where);
            foreach (ArtPart part in model.Parts)
            {
                string at = where + "/" + part.Name;
                Assert.IsFalse(string.IsNullOrEmpty(part.Name), at);
                Assert.AreEqual(0, part.Vertices.Count % 3, at);
                Assert.AreEqual(part.Vertices.Count, part.Normals.Count, at);
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    Vec3 n = part.Normals[i];
                    Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), at);
                    Assert.IsFalse(float.IsInfinity(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), at);
                    Assert.AreEqual(1f, n.Length, 0.001f, at + " normal length");

                    // Unity draws a triangle from the side cross(b - a, c - a) points to
                    Vec3 face = Vec3.Cross(b - a, c - a);
                    Assert.Greater(face.Length, 0f, at + " has a degenerate triangle");
                    Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, at + " winding");
                }

                Assert.That(part.Smoothness, Is.InRange(0f, 1f), at);
                Assert.That(part.Metallic, Is.InRange(0f, 1f), at);
                Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, at);
            }
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        private static void AssertSameSurface(ArtPart expected, ArtPart actual, string where)
        {
            Assert.IsNotNull(expected, where);
            Assert.IsNotNull(actual, where);
            Assert.AreEqual(expected.Color.R, actual.Color.R, where);
            Assert.AreEqual(expected.Color.G, actual.Color.G, where);
            Assert.AreEqual(expected.Color.B, actual.Color.B, where);
            Assert.AreEqual(expected.Smoothness, actual.Smoothness, where);
            Assert.AreEqual(expected.Metallic, actual.Metallic, where);
            Assert.AreEqual(expected.Emission.R + expected.Emission.G + expected.Emission.B,
                actual.Emission.R + actual.Emission.G + actual.Emission.B, where);
        }

        [Test]
        public void EveryModel_IsSoundGeometry()
        {
            int models = 0;
            foreach (ArtModel model in AllModels())
            {
                models++;
                AssertSound(model, model.Name);
                Assert.LessOrEqual(model.Parts.Count, 3, model.Name + ": a piece paints at most three surfaces");
            }
            Assert.Greater(models, 50);
        }

        [Test]
        public void Wood_SharesTheTreeArtsMaterials()
        {
            // The library's fallen log is bark and cut wood, its ranch fence's rails the rail wood:
            // the same colour and finish make the same material (ArtMeshFactory keys them so)
            ArtModel fallenLog = ArtLibrary.Build(ArtKind.FallenLog, 0);
            ArtModel ranchFence = ArtLibrary.Build(ArtKind.FenceRail, 0);
            ArtPart bark = Part(fallenLog, "bark");
            ArtPart cut = Part(fallenLog, "cut");
            ArtPart rail = Part(ranchFence, "rail");

            int checkedParts = 0;
            foreach (ArtModel model in AllModels())
            {
                foreach (ArtPart part in model.Parts)
                {
                    string at = model.Name + "/" + part.Name;
                    if (part.Name == MarginWoodArt.BarkPart) AssertSameSurface(bark, part, at);
                    else if (part.Name == MarginWoodArt.CutPart) AssertSameSurface(cut, part, at);
                    else if (part.Name == RailFenceArt.RailPart) AssertSameSurface(rail, part, at);
                    else
                    {
                        Assert.That(part.Name, Is.EqualTo(OutcropArt.StonePart).Or.EqualTo(OutcropArt.DarkStonePart)
                            .Or.EqualTo(OutcropArt.GrassPart).Or.EqualTo(GroundScatter.SnowPart), at);
                        continue;
                    }
                    checkedParts++;
                }
            }
            Assert.Greater(checkedParts, 30);
            Assert.AreEqual(MarginWoodArt.BarkPart, RailFenceArt.PostPart);
            Assert.AreEqual(MarginWoodArt.BarkPart, OutcropArt.EarthPart);
        }

        [Test]
        public void Outcrops_CostWhatTheBriefSays_AndReachNoFurtherThanTheirSkirt()
        {
            for (int i = 0; i < OutcropArt.Variants; i++)
            {
                OutcropArt.Outcrop outcrop = OutcropArt.Get(i);
                string at = "outcrop " + i;

                // 314 to 414 triangles each (vegetation brief): two or three boulders with their caps,
                // four clumps of grass and the skirt
                Assert.That(outcrop.TriangleCount, Is.InRange(314, 414), at);
                int sum = outcrop.Skirt.TriangleCount;
                foreach (OutcropArt.Piece piece in outcrop.Boulders) sum += piece.Model.TriangleCount;
                foreach (OutcropArt.Piece piece in outcrop.Clumps) sum += piece.Model.TriangleCount;
                Assert.AreEqual(sum, outcrop.TriangleCount, at);
                Assert.That(outcrop.Boulders.Count, Is.InRange(2, 3), at);
                Assert.AreEqual(4, outcrop.Clumps.Count, at);

                Assert.That(outcrop.Lead, Is.InRange(OutcropArt.LeadMin, OutcropArt.LeadMax), at);
                Assert.GreaterOrEqual(outcrop.Reach, OutcropArt.SkirtOuter * outcrop.Lead * 0.95f, at + " reaches less than its skirt");
                Assert.LessOrEqual(outcrop.Reach, 2f * outcrop.Lead, at + " reaches past its skirt");

                foreach (OutcropArt.Piece piece in outcrop.Boulders)
                {
                    Assert.IsTrue(piece.Solid, at);
                    Assert.Greater(piece.Settle, 0f, at);
                    piece.Model.Bounds(out Vec3 min, out Vec3 max);

                    // The boulder is squashed into the snow; its box sits inside it, no deeper than the box reaches
                    Assert.Less(min.Y, 0f, at + " a boulder sits on the snow, not in it");
                    Assert.Greater(max.Y, 0.3f, at);
                    Vec3 low = piece.SolidCentre - piece.SolidHalf, high = piece.SolidCentre + piece.SolidHalf;
                    Assert.IsTrue(low.X >= min.X && high.X <= max.X && low.Z >= min.Z && high.Z <= max.Z, at + " box wider than its boulder");
                    Assert.GreaterOrEqual(low.Y, Math.Max(min.Y, -0.4f) - 1e-4f, at);
                    Assert.AreEqual(max.Y, high.Y, 1e-4f, at);
                }

                foreach (OutcropArt.Piece piece in outcrop.Clumps)
                {
                    Assert.IsFalse(piece.Solid, at + " grass is never solid");
                    Assert.AreEqual(OutcropArt.GrassPart, piece.Model.Parts[0].Name, at);
                }
            }
        }

        [Test]
        public void Wood_IsLow_AndItsBoxesFitIt()
        {
            for (int i = 0; i < MarginWoodArt.StumpVariants; i++)
            {
                MarginWoodArt.Stump stump = MarginWoodArt.GetStump(i);
                string at = "stump " + i;
                stump.Model.Bounds(out Vec3 min, out Vec3 max);
                Assert.That(stump.Radius, Is.InRange(0.25f, 0.5f), at);
                Assert.That(stump.Top, Is.InRange(0.35f, 0.65f), at);
                Assert.Less(max.Y, stump.Top + 0.2f, at + " the snow cap stands too tall");
                Assert.Less(min.Y, 0f, at + " the foot is not in the snow");

                // The box reaches from under the snow to the cut, inside the stump's foot
                Assert.AreEqual(stump.Top, stump.SolidCentre.Y + stump.SolidHalf.Y, 1e-5f, at);
                Assert.Less(stump.SolidCentre.Y - stump.SolidHalf.Y, 0f, at);
                Assert.LessOrEqual(stump.SolidHalf.X, stump.Radius, at);
                Assert.LessOrEqual(stump.SolidHalf.Z, stump.Radius, at);
                Assert.AreEqual(39, stump.Model.TriangleCount, at);
            }

            for (int i = 0; i < MarginWoodArt.LogVariants; i++)
            {
                MarginWoodArt.Log log = MarginWoodArt.GetLog(i);
                string at = "log " + i;
                log.Model.Bounds(out Vec3 min, out Vec3 max);
                Assert.That(log.HalfLength, Is.InRange(1.25f, 2.3f), at);
                Assert.LessOrEqual(log.HalfWidth, 0.31f, at);
                Assert.LessOrEqual(log.Top, 0.56f, at + " a log stands too high to ride past");
                Assert.AreEqual(max.Y, log.Top, 1e-5f, at);
                Assert.Less(min.Y, 0.05f, at);

                Assert.LessOrEqual(log.SolidCentre.Y + log.SolidHalf.Y, log.Top, at);
                Assert.Less(log.SolidCentre.Y - log.SolidHalf.Y, 0f, at);
                Assert.LessOrEqual(log.SolidHalf.X, log.HalfWidth, at);
                Assert.LessOrEqual(log.SolidHalf.Z, log.HalfLength, at);
                Assert.AreEqual(30, log.Model.TriangleCount, at);
            }
        }

        [Test]
        public void Fence_RunsItsRailsFromPostToPost()
        {
            ArtModel span = RailFenceArt.Span();
            ArtModel post = RailFenceArt.LonePost();
            Assert.AreEqual(28, span.TriangleCount);
            Assert.AreEqual(10, post.TriangleCount);

            span.Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(RailFenceArt.PostHeight, max.Y, 1e-4f);
            Assert.Less(min.Y, 0f, "the post's foot is in the snow");
            Assert.Less(min.Z, 0f);
            Assert.Greater(max.Z, RailFenceArt.SpanLength, "the rails reach into the next post");
            Assert.Less(max.Z, RailFenceArt.SpanLength + 0.1f);

            ArtPart rails = Part(span, RailFenceArt.RailPart);
            Assert.IsNotNull(rails);
            foreach (Vec3 v in rails.Vertices)
            {
                Assert.That(v.Y, Is.InRange(RailFenceArt.LowRail - 0.07f, RailFenceArt.HighRail + 0.07f));
                Assert.Less(Math.Abs(v.X), 0.08f);
            }

            ArtPart posts = Part(span, RailFenceArt.PostPart);
            Assert.IsNotNull(posts);
            foreach (Vec3 v in posts.Vertices)
            {
                Assert.LessOrEqual(Math.Abs(v.X), 0.076f);
                Assert.LessOrEqual(Math.Abs(v.Z), 0.076f);
            }
            Assert.AreEqual(1, post.Parts.Count);
            Assert.AreEqual(RailFenceArt.PostPart, post.Parts[0].Name);
        }

        [Test]
        public void Models_AreBuiltOnce_AndTheVariantsWrap()
        {
            Assert.AreSame(OutcropArt.Get(0), OutcropArt.Get(OutcropArt.Variants));
            Assert.AreSame(OutcropArt.Get(OutcropArt.Variants - 1), OutcropArt.Get(-1));
            Assert.AreSame(MarginWoodArt.GetStump(2), MarginWoodArt.GetStump(2 + MarginWoodArt.StumpVariants));
            Assert.AreSame(MarginWoodArt.GetStump(MarginWoodArt.StumpVariants - 1), MarginWoodArt.GetStump(-1));
            Assert.AreSame(MarginWoodArt.GetLog(3), MarginWoodArt.GetLog(3 - MarginWoodArt.LogVariants));
            Assert.AreSame(RailFenceArt.Span(), RailFenceArt.Span());
            Assert.AreSame(RailFenceArt.LonePost(), RailFenceArt.LonePost());

            // No two variants alike
            for (int i = 1; i < OutcropArt.Variants; i++) Assert.AreNotEqual(OutcropArt.Get(i - 1).Lead, OutcropArt.Get(i).Lead);
            for (int i = 1; i < MarginWoodArt.StumpVariants; i++)
            {
                Assert.AreNotEqual(MarginWoodArt.GetStump(i - 1).Radius, MarginWoodArt.GetStump(i).Radius);
            }
            for (int i = 1; i < MarginWoodArt.LogVariants; i++)
            {
                Assert.AreNotEqual(MarginWoodArt.GetLog(i - 1).HalfLength, MarginWoodArt.GetLog(i).HalfLength);
            }
        }

        [Test]
        public void StampedChunks_AreSoundGeometry_FacingOutward()
        {
            // Turned, tilted and sheared onto rolling snow, every triangle stays sound, and the
            // faces that look up in the models still look up (a copy never turns one inside out)
            var s = new TerrainFeatureSettings();
            Func<double, double, double> snow = (x, z) => -0.15 * z + 1.5 * Math.Sin(x / 17.0) + 1.2 * Math.Cos(z / 23.0);
            int chunks = 0;
            foreach (int seed in new[] { 1, 42 })
            {
                for (int cx = -3; cx <= 3; cx++)
                {
                    for (int cz = 2; cz <= 32; cz += 5)
                    {
                        GroundItemsLayout.ChunkModels models = GroundItemsLayout.Build(seed, s, cx, cz, ChunkSize, snow, null, null);
                        if (models.Ground.TriangleCount == 0) continue;
                        chunks++;
                        string at = $"seed {seed} chunk ({cx}, {cz})";
                        if (models.Rocks.TriangleCount > 0) AssertSound(models.Rocks, at + " rocks");
                        AssertSound(models.Ground, at + " ground");

                        // Of the faces that lie flat, the open ones look up (the stumps' cuts, the
                        // posts' tops, the skirts' tops, the logs' top faces) and the closed snow
                        // caps cancel out: turned inside out, the flat faces would look down
                        double up = 0, down = 0;
                        foreach (ArtPart part in models.Ground.Parts)
                        {
                            for (int i = 0; i < part.Vertices.Count; i += 3)
                            {
                                Vec3 face = Vec3.Cross(part.Vertices[i + 1] - part.Vertices[i], part.Vertices[i + 2] - part.Vertices[i]);
                                float slope = face.Y / face.Length;
                                if (slope > 0.95f) up += face.Length;
                                else if (slope < -0.95f) down += face.Length;
                            }
                        }
                        Assert.Greater(up, 2 * down + 0.01, at + " the flat faces look down");
                    }
                }
            }
            Assert.Greater(chunks, 40);
        }
    }
}
