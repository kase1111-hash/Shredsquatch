using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using Shredsquatch.Throwing;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The props' models: sound geometry within budget, signs that face the rider and can spell
    /// what they say, lights that glow, balloons in different colours, and a snowman whose
    /// pieces add up to the whole.
    /// </summary>
    [TestFixture]
    public class PropArtTests
    {
        private static IEnumerable<ArtModel> AllModels()
        {
            for (int look = 0; look < PropArt.SnowmanLooks; look++)
            {
                yield return PropArt.Snowman(look);
                yield return PropArt.SnowmanBody(look);
                yield return PropArt.SnowmanHat(look);
            }
            yield return PropArt.SnowmanHead();

            for (int difficulty = 0; difficulty < PropArt.TrailDifficulties; difficulty++)
            {
                yield return PropArt.TrailSign(difficulty, "TREE RUN");
                yield return PropArt.TrailSign(difficulty, "CRUISER");
            }
            foreach (string word in WarningWords()) yield return PropArt.WarningSign(word);
            foreach (string text in InfoTexts()) yield return PropArt.InfoSign(text, PropLayout.InfoStyle(text));

            yield return PropArt.ChristmasTree();
            for (int colour = 0; colour < PropArt.BalloonColourCount; colour++)
            {
                for (int height = 0; height < PropArt.BalloonHeights; height++) yield return PropArt.Balloon(colour, height);
            }
            yield return PropArt.BalloonStake();
            yield return PropArt.Bit();
        }

        private static IEnumerable<string> WarningWords()
        {
            return new[] { PropLayout.DropWord, PropLayout.CliffWord, PropLayout.SlowWord, PropLayout.GlacierWord, PropLayout.CrevasseWord };
        }

        private static IEnumerable<string> InfoTexts()
        {
            foreach (string text in PropLayout.InfoTexts) yield return text;
            yield return PropLayout.HalfpipeText;
            for (int side = -1; side <= 1; side++)
            {
                yield return BigRideSigns.TextOf(BigRideKind.Canyon, side);
                yield return BigRideSigns.TextOf(BigRideKind.MineShaft, side);
            }
        }

        private static IEnumerable<string> TrailWords()
        {
            foreach (RunKind kind in Enum.GetValues(typeof(RunKind))) yield return PropLayout.TrailWord(kind);
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        [Test]
        public void EveryModel_IsSoundGeometryWithinBudget()
        {
            int models = 0;
            foreach (ArtModel model in AllModels())
            {
                models++;
                Assert.Greater(model.TriangleCount, 0, model.Name);
                Assert.Less(model.TriangleCount, 2500, model.Name);
                Assert.LessOrEqual(model.Parts.Count, 8, model.Name + ": each part is a draw call");

                foreach (ArtPart part in model.Parts)
                {
                    string where = model.Name + "/" + part.Name;
                    Assert.Greater(part.Vertices.Count, 0, where + " is empty");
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
                        Assert.Greater(Vec3.Dot(face.Normalized(), n), part.CreaseDegrees > 0f ? 0.8f : 0.999f, where + " winding");
                    }

                    Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                    Assert.That(part.Metallic, Is.InRange(0f, 1f), where);
                    Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, where + " glows too bright for WebGL");
                }
            }
            Assert.Greater(models, 40);
        }

        [Test]
        public void Props_AreAFewDrawCallsEach()
        {
            for (int look = 0; look < PropArt.SnowmanLooks; look++)
            {
                Assert.LessOrEqual(PropArt.Snowman(look).Parts.Count, 5, "standing snowman " + look);
            }
            foreach (string word in TrailWords())
            {
                for (int difficulty = 0; difficulty < PropArt.TrailDifficulties; difficulty++)
                {
                    Assert.LessOrEqual(PropArt.TrailSign(difficulty, word).Parts.Count, 4, word);
                }
            }
            foreach (string word in WarningWords()) Assert.LessOrEqual(PropArt.WarningSign(word).Parts.Count, 3, word);
            foreach (string text in InfoTexts()) Assert.LessOrEqual(PropArt.InfoSign(text, 0).Parts.Count, 3, text);
            Assert.LessOrEqual(PropArt.ChristmasTree().Parts.Count, 5);

            // A balloon is one draw call, its ribbon included
            for (int colour = 0; colour < PropArt.BalloonColourCount; colour++)
            {
                ArtModel balloon = PropArt.Balloon(colour, 1);
                Assert.AreEqual(1, balloon.Parts.Count);
                Assert.AreEqual(PropArt.LatexPart, balloon.Parts[0].Name);
            }
        }

        [Test]
        public void EverySignText_CanBeSpelledInTheBlockFont()
        {
            foreach (string word in TrailWords()) Assert.IsTrue(PropArt.CanWrite(word), word);
            foreach (string word in WarningWords()) Assert.IsTrue(PropArt.CanWrite(word), word);
            foreach (string text in InfoTexts()) Assert.IsTrue(PropArt.CanWrite(text), text);

            Assert.IsFalse(PropArt.CanWrite("WHAT?"));
            Assert.IsFalse(PropArt.CanWrite(""));
            Assert.IsFalse(PropArt.CanWrite(null));
        }

        [Test]
        public void SignLettering_FacesUphillAndFitsItsBoard()
        {
            foreach (string word in TrailWords())
            {
                ArtModel sign = PropArt.TrailSign(0, word);
                ArtPart ink = Part(sign, PropArt.InkPart);
                Assert.IsNotNull(ink, word);
                foreach (Vec3 n in ink.Normals) Assert.Less(n.Z, -0.999f, word + " letters face -Z, at the rider");

                // The letters stay on the board and in front of it
                sign.Bounds(out Vec3 min, out Vec3 max);
                Assert.LessOrEqual(PropArt.TextWidth(word, PropArt.TrailCell), PropArt.TrailSignWidth(word) - 0.2f, word);
                Assert.AreEqual(PropArt.TrailSignWidth(word), max.X - min.X, 0.06f, word + " is as wide as its board");
                foreach (Vec3 v in ink.Vertices) Assert.Less(v.Z, -0.05f, word + " lettering is in front of the board");
            }

            foreach (string text in InfoTexts())
            {
                ArtPart letters = Part(PropArt.InfoSign(text, PropLayout.InfoStyle(text)), PropArt.LettersPart);
                Assert.IsNotNull(letters, text);
                int forward = 0;
                foreach (Vec3 n in letters.Normals) if (n.Z < -0.999f) forward++;
                Assert.Greater(forward, letters.Normals.Count / 2, text + " letters face -Z");
            }

            foreach (string word in WarningWords())
            {
                ArtModel sign = PropArt.WarningSign(word);
                sign.Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(PropArt.WarningSignTop, max.Y, 0.01f, word);
                Assert.LessOrEqual(max.X - min.X, PropArt.WarningSignWidth(word) + 0.01f, word);
                Assert.IsFalse(Part(sign, "Face").Emission.IsBlack, word + " glows a little for the night");
            }
        }

        [Test]
        public void SignsStandOnTheSnowAtTheirStatedHeights()
        {
            PropArt.TrailSign(2, "TREE RUN").Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(PropArt.TrailSignTop, max.Y, 0.01f);
            Assert.Less(min.Y, 0f, "posts are sunk into the snow");

            PropArt.InfoSign("HOT COCOA", 1).Bounds(out min, out max);
            Assert.AreEqual(PropArt.InfoSignTop, max.Y, 0.01f);
            Assert.Less(min.Y, 0f);
            Assert.AreEqual(PropArt.InfoSignWidth("HOT COCOA") + 0.05f, max.X - min.X, 0.01f);

            // A way-board is read from further off
            string way = BigRideSigns.TextOf(BigRideKind.Canyon, -1);
            PropArt.InfoSign(way, BigRideSigns.CanyonStyle).Bounds(out min, out max);
            Assert.AreEqual(PropArt.InfoTopOf(way), max.Y, 0.01f);
            Assert.AreEqual(PropArt.InfoSignWidth(way) + 0.05f, max.X - min.X, 0.01f);
            Assert.Greater(PropArt.InfoTopOf(way), PropArt.InfoSignTop);
        }

        [Test]
        public void SignFaces_StandFarEnoughApartNotToFlickerOnWebGL()
        {
            // WebGL has no reversed depth: with the camera's 0.14 m near plane a 24-bit depth buffer
            // only tells apart faces about distance^2 / 2.35e6 m apart. Lettering clears its board
            // by two of those steps at 120 m, past where the rider can read it
            float step = 120f * 120f / (0.14f * 16777216f);
            Assert.GreaterOrEqual(PropArt.DecalLift, 2f * step);
            Assert.GreaterOrEqual(PropArt.BorderSetBack, PropArt.DecalLift);

            var signs = new List<ArtModel>();
            foreach (string word in TrailWords())
            {
                for (int difficulty = 0; difficulty < PropArt.TrailDifficulties; difficulty++) signs.Add(PropArt.TrailSign(difficulty, word));
            }
            foreach (string word in WarningWords()) signs.Add(PropArt.WarningSign(word));
            foreach (string text in InfoTexts()) signs.Add(PropArt.InfoSign(text, PropLayout.InfoStyle(text)));

            // Faces of different colours that the rider sees one over the other (both facing -Z,
            // overlapping as seen from the front) are at least DecalLift apart
            foreach (ArtModel sign in signs)
            {
                List<FrontFace> faces = FrontFaces(sign);
                Assert.Greater(faces.Count, 0, sign.Name);
                for (int i = 0; i < faces.Count; i++)
                {
                    for (int j = i + 1; j < faces.Count; j++)
                    {
                        FrontFace f = faces[i], g = faces[j];
                        if (f.Part == g.Part) continue;
                        float wide = Math.Min(f.MaxX, g.MaxX) - Math.Max(f.MinX, g.MinX);
                        float high = Math.Min(f.MaxY, g.MaxY) - Math.Max(f.MinY, g.MinY);
                        if (wide <= 0.001f || high <= 0.001f) continue;

                        Assert.GreaterOrEqual(Math.Abs(f.Z - g.Z), PropArt.DecalLift - 1e-4f,
                            sign.Name + ": " + sign.Parts[f.Part].Name + " at z " + f.Z + " over " + sign.Parts[g.Part].Name + " at z " + g.Z);
                    }
                }
            }
        }

        [Test]
        public void Snowman_PiecesAddUpToTheWhole()
        {
            for (int look = 0; look < PropArt.SnowmanLooks; look++)
            {
                int whole = PropArt.Snowman(look).TriangleCount;
                int pieces = PropArt.SnowmanBody(look).TriangleCount + PropArt.SnowmanHead().TriangleCount
                    + PropArt.SnowmanHat(look).TriangleCount;
                Assert.AreEqual(whole, pieces, "look " + look);

                PropArt.Snowman(look).Bounds(out Vec3 min, out Vec3 max);
                Assert.AreEqual(PropArt.SnowmanHeight(look), max.Y, 0.02f, "look " + look + " height");
                Assert.AreEqual(0f, min.Y, 0.05f, "look " + look + " stands on the snow");
                Assert.Less(min.Z, -0.4f, "look " + look + "'s nose points uphill");

                // The head piece is centred on its origin and the hat sits on its brim
                PropArt.SnowmanHead().Bounds(out Vec3 headMin, out Vec3 headMax);
                Assert.AreEqual(PropArt.SnowmanHeadRadius, headMax.Y, 0.03f);
                PropArt.SnowmanHat(look).Bounds(out Vec3 hatMin, out Vec3 hatMax);
                Assert.AreEqual(PropArt.SnowmanHatHeight(look), hatMax.Y, 0.02f);
                Assert.Greater(hatMin.Y, -0.02f);
            }

            // The looks really differ
            var seen = new HashSet<string>();
            for (int look = 0; look < PropArt.SnowmanLooks; look++)
            {
                ArtModel model = PropArt.Snowman(look);
                ArtPart hat = Part(model, "Hat");
                seen.Add(model.TriangleCount + ":" + hat.Color.R + "," + hat.Color.G + "," + hat.Color.B);
            }
            Assert.AreEqual(PropArt.SnowmanLooks, seen.Count);
        }

        [Test]
        public void ChristmasTree_HasThreeGlowingStringsAndAStar()
        {
            ArtModel tree = PropArt.ChristmasTree();
            for (int light = 0; light < 3; light++)
            {
                ArtPart part = Part(tree, PropArt.TreeLightPart(light));
                Assert.IsNotNull(part, PropArt.TreeLightPart(light));
                Assert.IsFalse(part.Emission.IsBlack, part.Name + " glows");
                ArtColor lit = PropArt.TreeLightColour(light);
                Assert.AreEqual(lit.R, part.Color.R, 1e-6f);
                Assert.AreEqual(lit.G, part.Color.G, 1e-6f);
                Assert.AreEqual(lit.B, part.Color.B, 1e-6f);
                Assert.GreaterOrEqual(part.TriangleCount, 8 * 10, part.Name + " has its share of bulbs");
            }

            tree.Bounds(out Vec3 min, out Vec3 max);
            Assert.AreEqual(PropArt.TreeHeight, max.Y, 0.02f);
            Assert.AreEqual(0f, min.Y, 0.01f);
            Assert.Less(Math.Max(max.X, -min.X), 1.4f);

            // The star is the gold string's, at the very top
            ArtPart gold = Part(tree, PropArt.LightsGoldPart);
            float top = float.MinValue;
            foreach (Vec3 v in gold.Vertices) top = Math.Max(top, v.Y);
            Assert.AreEqual(PropArt.TreeHeight, top, 0.02f);
        }

        [Test]
        public void ChristmasTree_ShotConeHoldsTheBranchesAndHugsTheNarrowTop()
        {
            // The cone's corners lie round its flat sides, the middle of each TreeHullRadius out
            for (int i = 0; i < PropArt.TreeHullSides; i++)
            {
                Vec3 a = PropArt.TreeHullCorner(i), b = PropArt.TreeHullCorner(i + 1);
                Assert.AreEqual(PropArt.TreeHullBaseY, a.Y, 1e-5f);
                Assert.AreEqual(PropArt.TreeHullRadius(PropArt.TreeHullBaseY), Radial((a + b) * 0.5f), 1e-4f);
            }
            Assert.GreaterOrEqual(PropArt.TreeHullTopY, PropArt.TreeHeight, "the apex is above the star's tip");
            Assert.AreEqual(0f, PropArt.TreeHullRadius(PropArt.TreeHullTopY + 0.01f));

            // Every branch and bulb is inside the cone's flat sides whichever way the tree turns,
            // and the star inside its box, so a throw that touches the tree is a hit. Below the
            // cone there is only the trunk, inside the solid one
            ArtModel tree = PropArt.ChristmasTree();
            foreach (ArtPart part in tree.Parts)
            {
                if (part.Name == "Gifts") continue;     // out on the snow in front: never a target
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    float low = Math.Min(part.Vertices[i].Y, Math.Min(part.Vertices[i + 1].Y, part.Vertices[i + 2].Y));
                    bool star = part.Name == PropArt.LightsGoldPart && low > 3f;
                    for (int k = 0; k < 3; k++)
                    {
                        Vec3 v = part.Vertices[i + k];
                        string where = part.Name + " at (" + v.X + ", " + v.Y + ", " + v.Z + ")";
                        if (star)
                        {
                            Assert.LessOrEqual(Math.Abs(v.X), PropArt.TreeStarReach, where);
                            Assert.LessOrEqual(Math.Abs(v.Y - PropArt.TreeStarY), PropArt.TreeStarReach, where);
                            Assert.LessOrEqual(Math.Abs(v.Z), PropArt.TreeStarDepth, where);
                        }
                        else if (v.Y >= PropArt.TreeHullBaseY)
                        {
                            Assert.LessOrEqual(Radial(v), PropArt.TreeHullRadius(v.Y) + 0.001f, where);
                        }
                        else
                        {
                            Assert.LessOrEqual(Radial(v), PropArt.TreeTrunkRadius, where);
                        }
                    }
                }
            }

            // The solid trunk stops inside the cone, so no throw splats on it beside the top
            for (int k = 0; k <= 100; k++)
            {
                float y = PropArt.TreeHullBaseY + (PropArt.TreeTrunkHeight - PropArt.TreeHullBaseY) * k / 100f;
                float r = PropArt.TreeTrunkRadius;
                float end = Math.Max(0f, Math.Max(r - y, y - (PropArt.TreeTrunkHeight - r)));
                float trunk = (float)Math.Sqrt(Math.Max(0f, r * r - end * end));
                Assert.LessOrEqual(trunk, PropArt.TreeHullRadius(y) + 1e-4f, "trunk at y " + y);
            }

            // From the top tier's hem to its tip, a throw that grazes the cone, even at a corner,
            // splats within a snowball's width of the needles
            ArtPart needles = Part(tree, "Needles");
            for (int k = 0; k <= 19; k++)
            {
                float y = 2.25f + 0.05f * k;
                float gap = PropArt.TreeHullRadius(y, true) - Reach(needles, y);
                Assert.LessOrEqual(gap, 2f * ThrowTuning.SnowballRadius, "at y " + y);
            }
        }

        [Test]
        public void Balloons_ComeInSixColoursAtThreeHeights()
        {
            var colours = new HashSet<string>();
            for (int colour = 0; colour < PropArt.BalloonColourCount; colour++)
            {
                ArtColor c = PropArt.BalloonColour(colour);
                colours.Add(c.R.ToString("F2") + c.G.ToString("F2") + c.B.ToString("F2"));

                float previous = 0f;
                for (int height = 0; height < PropArt.BalloonHeights; height++)
                {
                    PropArt.Balloon(colour, height).Bounds(out Vec3 min, out Vec3 max);
                    Assert.AreEqual(0f, min.Y, 0.02f, "the ribbon reaches down to the stake");
                    float centre = PropArt.BalloonCentre(height);
                    Assert.AreEqual(centre + PropArt.BalloonRadius * PropArt.BalloonStretch, max.Y, 0.02f);
                    Assert.Greater(centre, previous);
                    previous = centre;
                }
            }
            Assert.AreEqual(PropArt.BalloonColourCount, colours.Count, "every colour is its own");
            Assert.AreEqual(PropArt.BalloonColour(1).R, PropArt.BalloonColour(1 + PropArt.BalloonColourCount).R);
        }

        [Test]
        public void Models_AreTheSameEveryTime()
        {
            ArtModel first = PropArt.Snowman(1);
            ArtModel again = PropArt.Snowman(1);
            Assert.AreEqual(first.TriangleCount, again.TriangleCount);
            for (int p = 0; p < first.Parts.Count; p++)
            {
                for (int i = 0; i < first.Parts[p].Vertices.Count; i++)
                {
                    Vec3 a = first.Parts[p].Vertices[i], b = again.Parts[p].Vertices[i];
                    Assert.IsTrue(a.X == b.X && a.Y == b.Y && a.Z == b.Z);
                }
            }

            Assert.AreEqual(PropArt.Snowman(0).TriangleCount, PropArt.Snowman(PropArt.SnowmanLooks).TriangleCount, "looks wrap");
        }

        [Test]
        public void BlockText_IsOneQuadPerRunOfLitCells()
        {
            var b = new ModelBuilder("Text");
            b.Paint("Ink", new ArtColor(0f, 0f, 0f));
            float width = PropArt.BlockText(b, "HI", 0.1f, 0f);
            Assert.AreEqual(0.7f, width, 1e-5f);

            // H: 101 101 111 101 101 = 9 runs; I: 111 010 010 010 111 = 5 runs; two triangles each
            Assert.AreEqual((9 + 5) * 2, b.Build().TriangleCount);
            Assert.AreEqual(0f, PropArt.TextWidth("", 0.1f));
        }

        // A triangle facing the rider (-Z): its part, depth and extent as seen from the front
        private struct FrontFace
        {
            public int Part;
            public float Z, MinX, MaxX, MinY, MaxY;
        }

        private static List<FrontFace> FrontFaces(ArtModel model)
        {
            var faces = new List<FrontFace>();
            for (int p = 0; p < model.Parts.Count; p++)
            {
                ArtPart part = model.Parts[p];
                for (int i = 0; i < part.Vertices.Count; i += 3)
                {
                    if (part.Normals[i].Z > -0.999f) continue;
                    Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                    faces.Add(new FrontFace
                    {
                        Part = p,
                        Z = (a.Z + b.Z + c.Z) / 3f,
                        MinX = Math.Min(a.X, Math.Min(b.X, c.X)),
                        MaxX = Math.Max(a.X, Math.Max(b.X, c.X)),
                        MinY = Math.Min(a.Y, Math.Min(b.Y, c.Y)),
                        MaxY = Math.Max(a.Y, Math.Max(b.Y, c.Y))
                    });
                }
            }
            return faces;
        }

        private static float Radial(Vec3 v)
        {
            return (float)Math.Sqrt(v.X * v.X + v.Z * v.Z);
        }

        // How far a part reaches from the y axis where the level plane at height y cuts it
        private static float Reach(ArtPart part, float y)
        {
            float reach = 0f;
            for (int i = 0; i < part.Vertices.Count; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    Vec3 a = part.Vertices[i + k], b = part.Vertices[i + (k + 1) % 3];
                    if (a.Y == b.Y || (a.Y - y) * (b.Y - y) > 0f) continue;
                    reach = Math.Max(reach, Radial(Vec3.Lerp(a, b, (y - a.Y) / (b.Y - a.Y))));
                }
            }
            return reach;
        }
    }
}
