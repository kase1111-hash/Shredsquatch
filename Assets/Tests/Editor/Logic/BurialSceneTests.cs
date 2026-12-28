using System;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// A run's end under the avalanche: white, then the rider in the mound; the patrol is there at five seconds and
    /// digs at eight, both hands on the shovel; the scene waits for that, or for a press.
    /// </summary>
    [TestFixture]
    public class BurialSceneTests
    {
        [Test]
        public void TheWhite_CoversTheMoundsComing_AndGoes()
        {
            Assert.AreEqual(0f, BurialScene.White(-1f));
            Assert.AreEqual(0f, BurialScene.White(0f));
            Assert.AreEqual(1f, BurialScene.White(BurialScene.Laid), "the mound is laid behind it");
            Assert.AreEqual(0f, BurialScene.White(3f));
            float before = 1f;
            for (float t = BurialScene.WhiteHolds; t < 3f; t += 0.02f)
            {
                Assert.LessOrEqual(BurialScene.White(t), before + 1e-5f);
                before = BurialScene.White(t);
            }
        }

        [Test]
        public void ThePatrol_ComesAtFive_AndDigsFromEight()
        {
            Assert.AreEqual(5f, BurialScene.SeenAt(0));
            for (int i = 0; i < BurialScene.Patrollers; i++)
            {
                Assert.AreEqual(0f, BurialScene.RideAt(i, BurialScene.SeenAt(i)));
                Assert.AreEqual(1f, BurialScene.RideAt(i, BurialScene.StopsAt(i)), 1e-4f);
                Assert.IsFalse(BurialScene.OnFoot(i, BurialScene.StopsAt(i)));
                Assert.AreEqual(0f, BurialScene.Brakes(i, BurialScene.SeenAt(i) + 0.5f));
                Assert.Greater(BurialScene.Brakes(i, BurialScene.StopsAt(i) - 0.2f), 0.5f);
                Assert.AreEqual(0f, BurialScene.Brakes(i, BurialScene.StopsAt(i) + 0.01f));
                Assert.Greater(BurialScene.Shovelfuls(i, BurialScene.Seconds), 3f, "and is seen at it before the results come up by themselves");
            }
            Assert.IsTrue(BurialScene.OnFoot(0, BurialScene.DigFrom));
            Assert.AreEqual(0f, BurialScene.Shovelfuls(0, 8f), 1e-4f);
            Assert.AreEqual(1f, BurialScene.Mound(5f));
            Assert.AreEqual(BurialScene.DugDown, BurialScene.Mound(500f), 1e-4f, "dug down, never away");
        }

        [Test]
        public void TheWords_AreSaidToARiderWhoIsStillThere_AndFitABubble()
        {
            Assert.Greater(BurialScene.FirstLineAt, BurialScene.DigFrom);
            Assert.Greater(BurialScene.SecondLineAt, BurialScene.FirstLineAt + 2.5f);
            Assert.Less(BurialScene.SecondLineAt, BurialScene.Seconds - 2f);
            foreach (string line in new[] { BurialScene.FirstLine, BurialScene.SecondLine })
            {
                Assert.LessOrEqual(line.Length, 28);
                foreach (char c in line) Assert.IsTrue(c >= ' ' && c <= '~');
            }
        }

        [Test]
        public void TheMoment_LastsUntilTheyDig_OrUntilAPress()
        {
            var scene = new CatchScene();
            scene.Begin(BurialScene.Seconds);
            float seconds = 0f;
            while (!scene.Step(1f / 60f, false)) seconds += 1f / 60f;
            Assert.AreEqual(BurialScene.Seconds, seconds, 0.1f);

            scene.Begin(BurialScene.Seconds, BurialScene.SkipAfter);
            seconds = 0f;
            while (!scene.Step(1f / 60f, true)) seconds += 1f / 60f;
            Assert.AreEqual(BurialScene.SkipAfter, seconds, 0.1f, "a press ends it early");
            Assert.AreEqual(0f, BurialScene.White(seconds), 1e-3f, "but not before there is anything to see");

            scene.Begin();
            Assert.AreEqual(CatchScene.Seconds, scene.Lasts, "a catch is as long as ever");
            Assert.AreEqual(CatchScene.SkipAfter, scene.SkipFrom);
        }

        [Test]
        public void TheMound_HasTheRiderInItsMiddle_AndEndsOnTheSnow()
        {
            float middle = BurialArt.MoundAt(0f, 0f);
            Assert.That(middle, Is.InRange(0.6f, 1.05f), "waist-deep");
            float highest = 0f;
            for (int a = 0; a < 360; a += 10)
            {
                float x = MathF.Cos(a * MathF.PI / 180f), z = MathF.Sin(a * MathF.PI / 180f);
                Assert.LessOrEqual(BurialArt.MoundAt(x * (BurialArt.MoundRadius + 0.6f), z * (BurialArt.MoundRadius + 0.6f)), 0.02f);
                for (float r = 0f; r < BurialArt.MoundRadius; r += 0.1f) highest = MathF.Max(highest, BurialArt.MoundAt(x * r, z * r));
            }
            Assert.LessOrEqual(highest, 1.25f, "the rider's chest and arms are over it");
        }

        [Test]
        public void TheModels_KeepToTheirBudgets()
        {
            foreach ((ArtModel model, int triangles) in new[] { (BurialArt.Mound(), 1500), (BurialArt.Shovel(), 260), (BurialArt.Shovelful(), 180), (SnowballArt.Build(), 200) })
            {
                Assert.LessOrEqual(model.TriangleCount, triangles, model.Name);
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), model.Name + " " + part.Name);
                }
            }
        }

        private static NpcPoseInput Digging(float through, float side) => new NpcPoseInput
        {
            Style = NpcStyle.OnFoot, Stand = 1f, Gesture = NpcGesture.Dig, GestureWeight = 1f, GestureSide = side, Dig = through, Time = 2f
        };

        [Test]
        public void BothHands_AreOnTheShovel_AllThrough()
        {
            foreach (float side in new[] { -1f, 1f })
            for (float t = 0f; t < 2f; t += 0.02f)
            {
                NpcPoseInput input = Digging(t, side);
                var pose = new NpcPose();
                pose.Solve(input);
                NpcPose.DigShaft(input, out Vec3 grip, out Vec3 down);
                foreach (bool left in new[] { false, true })
                {
                    NpcBone arm = left ? NpcBone.ForearmL : NpcBone.ForearmR;
                    Vec3 hand = pose.Position[(int)arm] + pose.Axis[(int)arm] * NpcRig.ForearmLength;
                    float along = Vec3.Dot(hand - grip, down);
                    float off = (hand - grip - down * along).Length;
                    Assert.Less(off, 0.16f, $"side {side} through {t:0.00}: the {(left ? "left" : "right")} hand is off the shaft");
                    Assert.That(along, Is.InRange(-0.14f, BurialArt.ShovelLength * 0.6f), $"side {side} through {t:0.00}");
                }
                for (int i = 0; i < pose.Position.Length; i++) Assert.IsFalse(float.IsNaN(pose.Position[i].Y + pose.Axis[i].Y + pose.Front[i].Y));
            }
        }

        [Test]
        public void TheBlade_GoesIn_ComesUpAndThrowsToTheSide()
        {
            foreach (float side in new[] { -1f, 1f })
            {
                Vec3 Blade(float t)
                {
                    NpcPose.DigShaft(Digging(t, side), out Vec3 grip, out Vec3 down);
                    return grip + down * BurialArt.ShovelLength;
                }
                Assert.Less(Blade(NpcPose.DigIn).Y, 0.25f, "in the snow");
                Assert.Greater(Blade(NpcPose.DigUp).Y, Blade(NpcPose.DigIn).Y + 0.3f, "lifted");
                Assert.Greater(side * Blade(NpcPose.DigThrows).X, 0.4f, "and over to the side it is thrown to");
            }
            Assert.IsFalse(NpcPose.DigLoaded(0.1f));
            Assert.IsTrue(NpcPose.DigLoaded(3.4f));
            Assert.IsFalse(NpcPose.DigLoaded(0.9f));
        }

        [Test]
        public void TheView_TakesInTheRiderAndTheDiggers()
        {
            // The anchor a little up the hill from the rider, the lens some metres down it
            var eye = new Vec3(2.6f, 1.0f, 4.2f);
            foreach (float aspect in new[] { 16f / 9f, 20f / 9f, 9f / 19f })
            {
                CatchShot.Frame(eye, new Vec3(0f, 0.36f, -AvalancheLook), new Vec3(0f, 0f, 0f), aspect, 0f, out float yaw, out float pitch, out float fov, 1.95f, 2f);
                CatchShot.Frame(eye, new Vec3(0f, 0.36f, -AvalancheLook), new Vec3(0f, 0f, 0f), aspect, 0f, out _, out _, out float narrow, 1.95f, 0.5f);
                Assert.IsFalse(float.IsNaN(yaw + pitch + fov));
                Assert.GreaterOrEqual(fov, narrow, "wider for more to the sides");
            }
        }

        private const float AvalancheLook = 1.2f;

        [Test]
        public void TheEndHasItsOwnTitle()
        {
            Assert.AreEqual("BURIED!", RunEndText.Title(RunEndReason.Buried));
            Assert.AreNotEqual(RunEndText.Title(RunEndReason.Caught), RunEndText.Title(RunEndReason.Buried));
        }
    }
}
