using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The darts' art and the game corner's: small enough to be made on the way to it, whole numbers, and the rings drawn where they count.</summary>
    [TestFixture]
    public class DartsArtTests
    {
        private static IEnumerable<(string Name, ArtModel Model, int Budget)> Everything()
        {
            yield return ("board", DartsArt.Board(MiniGameText.Name(MiniGameKind.Darts)), 1800);
            yield return ("runner", DartsArt.Runner(), 80);
            yield return ("dart", DartsArt.Dart(false), 120);
            yield return ("gold dart", DartsArt.Dart(true), 120);
            yield return ("hand", DartsArt.Hand(), 400);
            yield return ("aim", DartsArt.Aim(), 120);
            yield return ("aim's dot", DartsArt.AimDot(), 60);
            yield return ("rug", GameCornerArt.Rug(2.1f, 8f), 900);
            yield return ("sign", GameCornerArt.Sign(MiniGameText.Corner, 5f), 1200);
        }

        [Test]
        public void EveryModel_IsSoundAndWithinItsBudget()
        {
            int all = 0;
            foreach ((string name, ArtModel model, int budget) in Everything())
            {
                Assert.That(model.TriangleCount, Is.InRange(1, budget), name);
                all += model.TriangleCount;
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) Assert.IsTrue(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z), name);
                    Assert.AreEqual(0, part.Vertices.Count % 3, name);
                }
            }
            Assert.LessOrEqual(all, 4200, "with the regular and six darts under what the lodge's games may cost");
        }

        [Test]
        public void TheRings_AreDrawnWhereTheyCount()
        {
            // Each ring's edge is an edge of the picture: some corner of the board lies on it, right on the face
            ArtModel board = DartsArt.Board("DARTS");
            for (int ring = 0; ring < DartsBoard.Rings; ring++)
            {
                float reach = DartsBoard.ReachOf(ring), best = 9f;
                foreach (ArtPart part in board.Parts)
                {
                    foreach (Vec3 v in part.Vertices)
                    {
                        if (MathF.Abs(v.Z - DartsBoard.FaceZ) > 0.012f) continue;
                        float away = MathF.Sqrt(v.X * v.X + (v.Y - DartsBoard.MiddleY) * (v.Y - DartsBoard.MiddleY));
                        best = Math.Min(best, MathF.Abs(away - reach));
                    }
                }
                Assert.Less(best, 0.004f, "the ring for " + DartsBoard.PointsOf(ring));
            }
        }

        [Test]
        public void TheRug_LiesFlat_AndTheSignHangsOverHeads()
        {
            foreach (ArtPart part in GameCornerArt.Rug(2.1f, 8f).Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    Assert.Less(v.Y, 0.15f, "nothing to trip over: a hand's breadth over the snow under the floor");
                    Assert.Less(MathF.Abs(v.X), 2.4f);
                }
            }
            float lowest = 9f;
            foreach (ArtPart part in GameCornerArt.Sign(MiniGameText.Corner, 5f).Parts) foreach (Vec3 v in part.Vertices) lowest = Math.Min(lowest, v.Y);
            Assert.Greater(4.9f + lowest, 3.2f, "a rider who jumps clears it");
        }
    }
}
