using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// What a game of curling looks like: where the Keeper, the stones, the broom and the cameras are (CurlingStage), the
    /// Keeper's body (CurlingKeeperPose) and the models (CurlingArt).
    /// </summary>
    [TestFixture]
    public class CurlingStageTests
    {
        private const float Dt = 1f / 60f;

        // Plays a whole game, thrown in the green, and shows it frame by frame
        private static void Watch(bool tall, int side, Action<CurlingGame, CurlingStage> each)
        {
            var game = new CurlingGame();
            var stage = new CurlingStage { ApronSide = side };
            game.Begin(CurlingLevel.Normal, 5);
            for (int i = 0; i < 60 * 200; i++)
            {
                if (game.Phase == CurlingPhase.Card && game.InPhase > 2f) game.Play();
                if (game.Phase == CurlingPhase.Result && game.InPhase > 6f) return;
                bool hold = game.Phase == CurlingPhase.Aim && game.InPhase > 0.5f
                    || game.Phase == CurlingPhase.Weight && game.Bar < CurlingBar.Middle
                    || game.Phase == CurlingPhase.Slide && game.InPhase > 1f && game.InPhase < 2f;
                game.Advance(Dt, 0f, hold);
                stage.Step(game, Dt, tall);
                each(game, stage);
            }
            Assert.Fail("the game did not end");
        }

        [Test]
        public void TheCamera_GlidesAboveTheIce_AndNeverCutsWithinAGame()
        {
            foreach (bool tall in new[] { false, true })
            foreach (int side in new[] { -1, 1 })
            {
                Vec3 was = default;
                bool first = true;
                Watch(tall, side, (game, stage) =>
                {
                    Assert.Greater(stage.Eye.Y, 0.8f, game.Phase.ToString());
                    Assert.That(stage.FieldOfView, Is.InRange(40f, 70f));
                    Assert.Greater((stage.Look - stage.Eye).Length, 1f, "it looks somewhere");
                    if (!first) Assert.Less((stage.Eye - was).Length, 0.55f, "a frame in " + game.Phase + " at " + game.InPhase);
                    was = stage.Eye;
                    first = false;
                });
            }
        }

        [Test]
        public void TheStoneBeingPlayed_IsInThePicture()
        {
            foreach (bool tall in new[] { false, true })
            {
                float aspect = tall ? 0.46f : 1.78f;
                Watch(tall, 1, (game, stage) =>
                {
                    Vec3 stone;
                    if (game.Phase == CurlingPhase.Aim && game.InPhase > 1.5f && stage.HasHeldStone) stone = stage.HeldStone;
                    else if (game.Phase == CurlingPhase.Slide && game.InPhase > 0.6f && game.LastStone.InPlay) stone = new Vec3(game.LastStone.X, 0f, game.LastStone.Z);
                    else return;

                    Vec3 ahead = (stage.Look - stage.Eye).Normalized(), right = Vec3.Cross(Vec3.Up, ahead).Normalized(), up = Vec3.Cross(ahead, right);
                    Vec3 to = stone - stage.Eye;
                    float deep = Vec3.Dot(to, ahead), half = MathF.Tan(stage.FieldOfView * MathF.PI / 360f);
                    Assert.Greater(deep, 0.5f);
                    float x = Vec3.Dot(to, right) / (deep * half * aspect), y = Vec3.Dot(to, up) / (deep * half);
                    string at = $"{game.Phase} at {game.InPhase:0.0}: ({x:0.00}, {y:0.00})";
                    Assert.Less(MathF.Abs(x), 0.8f, at);
                    // Over the big button at the foot of the page
                    Assert.That(y, Is.InRange(-0.5f, 0.75f), at);
                });
            }
        }

        [Test]
        public void TheKeeper_IsNeverInAStonesWay()
        {
            Watch(false, 1, (game, stage) =>
            {
                Assert.IsFalse(float.IsNaN(stage.KeeperAt.X + stage.KeeperYaw));
                foreach (CurlingStone stone in game.Sim.Stones.Take(game.Sim.Thrown))
                {
                    if (stone.State != CurlingStoneState.Moving) continue;
                    float dx = stone.X - stage.KeeperAt.X, dz = stone.Z - stage.KeeperAt.Z;
                    Assert.Greater(dx * dx + dz * dz, 0.5f * 0.5f, game.Phase + " at " + game.InPhase);
                }
            });
        }

        [Test]
        public void TheBroom_IsOutOnlyForTheSweeper_AndOnTheIceWhenItSweeps()
        {
            int swept = 0;
            Watch(false, 1, (game, stage) =>
            {
                if (game.Phase == CurlingPhase.Aim) Assert.IsFalse(stage.BroomOut && game.InPhase > 1f);
                if (!game.Sweeping || game.InPhase < 1.5f) return;
                swept++;
                Assert.IsTrue(stage.BroomOut);
                Assert.Less(stage.BroomAt.Y, 0.05f);
                Assert.Greater(stage.BroomAt.Z, game.LastStone.Z, "in front of the stone");
            });
            Assert.Greater(swept, 10);
        }

        [Test]
        public void Idle_TheKeeperWaitsBesideTheMat_AndWavesAtWhoeverComesNear()
        {
            foreach (int side in new[] { -1, 1 })
            {
                var stage = new CurlingStage { ApronSide = side };
                for (int i = 0; i < 60; i++) stage.Idle(side * 14f, -200f, Dt);
                Assert.AreEqual(0f, stage.KeeperWave, 0.01f);
                Assert.AreEqual(side, Math.Sign(stage.KeeperAt.X));
                Assert.Greater(MathF.Abs(stage.KeeperAt.X), CurlingRink.HalfWidth, "beside the sheet");
                for (int i = 0; i < 60; i++) stage.Idle(side * 14f, -40f, Dt);
                Assert.Greater(stage.KeeperWave, 0.95f);

                // Turned to the rider
                float dx = side * 14f - stage.KeeperAt.X, dz = -40f - stage.KeeperAt.Z, far = MathF.Sqrt(dx * dx + dz * dz);
                Assert.AreEqual(dx / far, MathF.Sin(stage.KeeperYaw), 0.01f);
                Assert.AreEqual(dz / far, MathF.Cos(stage.KeeperYaw), 0.01f);
                Assert.IsFalse(stage.HasHeldStone);
                Assert.IsFalse(stage.BroomOut);
            }
        }

        // ---- The Keeper's body -----------------------------------------------------------------

        [Test]
        public void EveryPose_KeepsItsLimbs_AndStaysOutOfTheIce()
        {
            var pose = new CurlingKeeperPose();
            for (float lunge = 0f; lunge <= 1f; lunge += 0.25f)
            foreach (float cheer in new[] { 0f, 0.5f, 1f })
            foreach (float wave in new[] { 0f, 1f })
            for (float t = 0f; t < 2f; t += 0.23f)
            {
                pose.Solve(lunge, cheer, wave, 0f, t);
                string at = $"lunge {lunge} cheer {cheer} wave {wave}";
                for (int i = 0; i < NpcRig.BoneCount; i++)
                {
                    Assert.IsFalse(float.IsNaN(pose.Position[i].X + pose.Position[i].Y + pose.Position[i].Z), at + " " + (NpcBone)i);
                    Assert.AreEqual(1f, pose.Axis[i].Length, 0.02f, at + " " + (NpcBone)i);
                    Assert.Greater(pose.Position[i].Y, -0.02f, at + " " + (NpcBone)i);
                }
                foreach (NpcBone forearm in new[] { NpcBone.ForearmL, NpcBone.ForearmR })
                {
                    Assert.Greater((pose.Position[(int)forearm] + pose.Axis[(int)forearm] * NpcRig.ForearmLength).Y, 0.02f, at + " " + forearm);
                }
            }
        }

        [Test]
        public void DownInTheLunge_TheHandIsOnTheStone()
        {
            var pose = new CurlingKeeperPose();
            pose.Solve(1f, 0f, 0f, 0f, 0f);
            Vec3 hand = pose.Position[(int)NpcBone.ForearmR] + pose.Axis[(int)NpcBone.ForearmR] * NpcRig.ForearmLength;
            Assert.Less((hand - CurlingKeeperPose.StoneHand).Length, 0.12f);
            Assert.Less(pose.Position[(int)NpcBone.Head].Y, 1.2f, "right down");
        }

        // ---- The models ------------------------------------------------------------------------

        private static IEnumerable<(string Name, ArtModel Model, int Most, int Draws)> Models()
        {
            yield return ("sheet", CurlingArt.Sheet(CurlingRink.Length, CurlingRink.HalfWidth, CurlingRink.ReleaseZ, CurlingRink.TeeZ, CurlingRink.HouseRadius,
                CurlingRink.SecondRing, CurlingRink.ThirdRing, CurlingRink.Button, CurlingRink.HackZ), 3500, 9);
            yield return ("gold stone", CurlingArt.Stone(true, CurlingRink.StoneRadius), 700, 3);
            yield return ("red stone", CurlingArt.Stone(false, CurlingRink.StoneRadius), 700, 3);
            yield return ("broom", CurlingArt.Broom(true, CurlingKeeperPose.BroomBelow), 300, 4);
            yield return ("mat", CurlingArt.Mat(3.4f, 4f, 1), 300, 4);
            yield return ("sign", CurlingArt.Sign(CurlingText.Sign), 1500, 6);
            yield return ("dot", CurlingArt.WayDot(), 10, 1);
        }

        [Test]
        public void TheModels_AreSoundAndLight()
        {
            foreach ((string name, ArtModel model, int most, int draws) in Models())
            {
                Assert.LessOrEqual(model.TriangleCount, most, name);
                Assert.LessOrEqual(model.Parts.Count, draws, name + ": a draw call each");
                ArtProbe.AssertSound(model);
            }
        }

        [Test]
        public void AStone_IsAsWideAsItsRules_AndTheSidesColoursDiffer()
        {
            ArtModel gold = CurlingArt.Stone(true, CurlingRink.StoneRadius), red = CurlingArt.Stone(false, CurlingRink.StoneRadius);
            float reach = gold.Parts.SelectMany(p => p.Vertices).Max(v => MathF.Sqrt(v.X * v.X + v.Z * v.Z));
            float top = gold.Parts.SelectMany(p => p.Vertices).Max(v => v.Y);
            Assert.AreEqual(CurlingRink.StoneRadius, reach, 0.01f);
            Assert.That(top, Is.InRange(0.25f, 0.45f), "with its handle");
            ArtColor a = gold.Parts.First(p => p.Name == CurlingArt.ColourPart).Color, b = red.Parts.First(p => p.Name == CurlingArt.ColourPart).Color;
            Assert.Greater(MathF.Abs(a.G - b.G), 0.4f, "told apart by more than their red");
        }

        [Test]
        public void TheSheet_LiesFlat_NothingButItsBuntingStandsUp()
        {
            ArtModel sheet = CurlingArt.Sheet(CurlingRink.Length, CurlingRink.HalfWidth, CurlingRink.ReleaseZ, CurlingRink.TeeZ, CurlingRink.HouseRadius,
                CurlingRink.SecondRing, CurlingRink.ThirdRing, CurlingRink.Button, CurlingRink.HackZ);
            foreach (ArtPart part in sheet.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    // Where the stones go
                    if (MathF.Abs(v.X) > CurlingRink.HalfWidth - 0.1f || v.Z < CurlingRink.ReleaseZ || v.Z > CurlingRink.Length - 0.5f) continue;
                    Assert.LessOrEqual(v.Y, CurlingArt.SheetHeight + 0.03f, part.Name);
                }
            }
        }
    }
}
