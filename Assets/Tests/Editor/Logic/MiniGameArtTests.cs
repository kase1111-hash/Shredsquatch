using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.MiniGames;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The art of the ice fishing, the toasting and the shuffleboard: whole numbers, small enough to be made on the way there, drawn where the games count.</summary>
    [TestFixture]
    public class MiniGameArtTests
    {
        private static IEnumerable<(string Name, ArtModel Model, int Budget)> OnTheLake()
        {
            string word = MiniGameText.Name(MiniGameKind.IceFishing);
            yield return ("site", FishingArt.Site(), 1400);
            yield return ("mat", FishingArt.Mat(3.4f, 4f, 1), 120);
            yield return ("sign", FishingArt.Sign(word, 1), 1000);
            yield return ("sign the other way", FishingArt.Sign(word, -1), 1000);
            yield return ("handle", FishingArt.Handle(), 400);
            yield return ("hand", FishingArt.Hand(), 500);
            yield return ("crank", FishingArt.Crank(), 120);
            yield return ("crank's hand", FishingArt.CrankHand(), 350);
            yield return ("rod", FishingArt.RodDot(), 4);
            yield return ("line", FishingArt.LineDot(), 4);
            yield return ("float", FishingArt.Float(), 200);
            yield return ("bang", FishingArt.Bang(), 100);
            yield return ("splash", FishingArt.Splash(), 400);
            yield return ("shadow", FishingArt.Shadow(), 60);
            for (int i = 1; i < FishingKinds.Count; i++) yield return (((FishingCatch)i).ToString(), FishingArt.Fish((FishingCatch)i), 600);
        }

        private static IEnumerable<(string Name, ArtModel Model, int Budget)> InTheLodge()
        {
            yield return ("toasting table", ToastArt.Table(), 1200);
            yield return ("stick", ToastArt.Stick(), 200);
            yield return ("hand", ToastArt.Hand(), 500);
            yield return ("flame", ToastArt.Flame(), 160);
            yield return ("sparks", ToastArt.Sparks(), 320);
            yield return ("smoke", ToastArt.Smoke(), 320);
            yield return ("shuffleboard", ShuffleArt.Table(), 900);
            yield return ("gold puck", ShuffleArt.Puck(true), 180);
            yield return ("red puck", ShuffleArt.Puck(false), 180);
            yield return ("way", ShuffleArt.WayDot(), 4);
        }

        [Test]
        public void EveryModel_IsSoundAndWithinItsBudget()
        {
            foreach (var models in new[] { OnTheLake(), InTheLodge() })
            {
                foreach ((string name, ArtModel model, int budget) in models)
                {
                    Assert.That(model.TriangleCount, Is.InRange(1, budget), name);
                    foreach (ArtPart part in model.Parts)
                    {
                        Assert.AreEqual(0, part.Vertices.Count % 3, name);
                        foreach (Vec3 v in part.Vertices) Assert.IsTrue(float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z), name);
                    }
                }
            }
            ArtPart marshmallow = ToastArt.Marshmallow();
            Assert.LessOrEqual(marshmallow.Vertices.Count / 3, 400);
            Assert.AreEqual(marshmallow.Vertices.Count, marshmallow.Uvs.Count, "it is painted");
        }

        [Test]
        public void TheShuffleboardsFields_AreWhereTheyCount()
        {
            ArtModel table = ShuffleArt.Table();
            float[] from = { ShuffleTable.OneZ, ShuffleTable.TwoZ, ShuffleTable.ThreeZ, ShuffleTable.Length };
            for (int i = 0; i < 3; i++)
            {
                float low = 99f, high = 0f;
                foreach (ArtPart part in table.Parts)
                {
                    if (part.Name != "Field" + (i + 1)) continue;
                    foreach (Vec3 v in part.Vertices)
                    {
                        low = Math.Min(low, v.Z);
                        high = Math.Max(high, v.Z);
                        Assert.AreEqual(ShuffleTable.Height, v.Y, 1e-4f);
                        Assert.AreEqual(ShuffleTable.Half, Math.Abs(v.X), 1e-4f);
                    }
                }
                Assert.AreEqual(from[i], low, 1e-4f);
                Assert.AreEqual(from[i + 1], high, 1e-4f);
            }
        }

        [Test]
        public void EveryCamera_SeesWhatItsGameIsAbout()
        {
            // The middle of the picture is no further than the game's things, and the eye is over the floor
            var games = new (IMiniGame Game, Func<IMiniGame, MiniGameInput> Hand)[]
            {
                (new FishingGame(), Of<FishingGame>(new Hand(Hand.Fair, 2).Fishing)), (new ToastGame(), Of<ToastGame>(new Hand(Hand.Fair, 2).Toasting)),
                (new ShuffleGame(), Of<ShuffleGame>(new Hand(Hand.Fair, 2).Shuffling))
            };
            foreach ((IMiniGame game, Func<IMiniGame, MiniGameInput> hand) in games)
            {
                game.Begin(Difficulty.Normal, 2);
                foreach (bool tall in new[] { false, true })
                {
                    game.Begin(Difficulty.Normal, 2);
                    for (int i = 0; i < 60 * 200 && !game.Over; i++)
                    {
                        game.Step(1f / 60f, hand(game));
                        game.Stage(tall, out Vec3 eye, out Vec3 look, out float field);
                        Assert.That(eye.Y, Is.InRange(0.5f, 3.2f), game.Kind.ToString());
                        Assert.Less(eye.Length, 7f);
                        Assert.Greater((look - eye).Length, 0.3f);
                        Assert.That(field, Is.InRange(25f, 75f));
                    }
                    Assert.IsTrue(game.Over);
                }
            }
        }

        private static Func<IMiniGame, MiniGameInput> Of<T>(Func<T, MiniGameInput> hand) where T : class, IMiniGame => game => hand((T)game);
    }
}
