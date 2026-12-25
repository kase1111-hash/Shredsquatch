using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cape: it hangs, it streams the way the wind goes, it settles, and whatever is done to it the
    /// cloth never goes through the body, a leg or the snow.
    /// </summary>
    [TestFixture]
    public class CapeSwingTests
    {
        private const float Dt = 1f / 60f;
        private static readonly Vec3 Down = new Vec3(0f, -1f, 0f);

        private static CapeSwing Run(CapeSwing cape, Vec3 down, Vec3 air, float seconds, float dt = Dt)
        {
            for (float t = 0f; t < seconds; t += dt)
            {
                cape.ClearStops();
                cape.AddBack();
                cape.Step(down, air, Vec3.Zero, dt);
            }
            return cape;
        }

        private static Vec3[] Chain(CapeSwing cape)
        {
            var joints = new Vec3[CapeSwing.Panels + 1];
            joints[0] = CapeArt.Joint(0);
            for (int i = 0; i < CapeSwing.Panels; i++)
            {
                joints[i + 1] = joints[i] + CapeArt.Turned(new Vec3(0f, -CapeArt.PanelLength, 0f), cape.Back(i), cape.Aside(i));
            }
            return joints;
        }

        // How far outside a stop the chain's line passes it, seen from the side
        private static float Outside(Vec3[] chain, float y, float z, float radius)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i + 1 < chain.Length; i++)
            {
                for (int k = 0; k <= 20; k++)
                {
                    Vec3 p = chain[i] + (chain[i + 1] - chain[i]) * (k / 20f);
                    nearest = Math.Min(nearest, MathF.Sqrt((p.Y - y) * (p.Y - y) + (p.Z - z) * (p.Z - z)));
                }
            }
            return nearest - radius;
        }

        [Test]
        public void InStillAir_ItHangsDownHisBack()
        {
            CapeSwing cape = Run(new CapeSwing(), Down, Vec3.Zero, 3f);
            for (int i = 0; i < CapeSwing.Panels; i++)
            {
                Assert.That(cape.Back(i), Is.InRange(-8f, 20f), "panel " + i);
                Assert.AreEqual(0f, cape.Aside(i), 1f, "panel " + i);
            }
        }

        [Test]
        public void TheFaster_TheHigherItFlies_AndTheHemHighest()
        {
            float last = 0f;
            foreach (float speed in new[] { 5f, 12f, 20f, 30f })
            {
                CapeSwing cape = Run(new CapeSwing(), Down, new Vec3(0f, 0f, -speed), 3f);
                float mean = 0f;
                for (int i = 0; i < CapeSwing.Panels; i++) mean += cape.Back(i) / CapeSwing.Panels;
                Assert.Greater(mean, last + 5f, speed + " m/s");
                last = mean;
            }
            Assert.That(last, Is.InRange(55f, 100f), "out behind him, not over his head");

            CapeSwing.Hang(Down, new Vec3(0f, 0f, -15f), 1f, out float back, out float aside);
            Assert.AreEqual(45f, back, 0.5f, "the wind as strong as its weight");
            Assert.AreEqual(0f, aside, 1e-3f);
        }

        [Test]
        public void WindFromTheSide_TakesItToTheOther()
        {
            Assert.Greater(Run(new CapeSwing(), Down, new Vec3(20f, 0f, -5f), 2f).Aside(2), 30f);
            Assert.Less(Run(new CapeSwing(), Down, new Vec3(-20f, 0f, -5f), 2f).Aside(2), -30f);

            // Wind in his back lays it on his back
            Assert.Less(Run(new CapeSwing(), Down, new Vec3(0f, 0f, 20f), 2f).Back(0), 5f);
        }

        [Test]
        public void ItSwingsTheSame_AtEveryFrameRate()
        {
            float expected = After(240);
            foreach (int fps in new[] { 30, 60, 144 }) Assert.AreEqual(expected, After(fps), 6f, fps + " fps");
        }

        // The hem's angle a little after the wind got up
        private static float After(int fps)
        {
            CapeSwing cape = Run(new CapeSwing(), Down, Vec3.Zero, 1f, 1f / fps);
            return Run(cape, Down, new Vec3(0f, 0f, -14f), 0.5f, 1f / fps).Back(3);
        }

        [Test]
        public void ItNeverGoesThroughHisBackOrHisLegs()
        {
            var random = new ArtRandom(7);
            for (int round = 0; round < 60; round++)
            {
                var cape = new CapeSwing();

                // A pair of legs somewhere they can be: thighs out ahead or straight down, shins back under him
                float lift = random.Range(-10f, 110f) * MathF.PI / 180f, fold = random.Range(0f, 120f) * MathF.PI / 180f;
                var knee = new Vec3(0.12f, -0.42f * MathF.Cos(lift), 0.42f * MathF.Sin(lift));
                Vec3 foot = knee + new Vec3(0f, -0.42f * MathF.Cos(lift - fold), 0.42f * MathF.Sin(lift - fold));
                for (int step = 0; step < 90; step++)
                {
                    var air = new Vec3(random.Range(-35f, 35f), random.Range(-15f, 15f), random.Range(-35f, 35f));
                    var knock = new Vec3(random.Range(-3f, 3f), 0f, random.Range(-3f, 3f));
                    cape.ClearStops();
                    cape.AddBack();
                    cape.AddLimb(new Vec3(0.1f, 0f, 0f), knee, 0.075f);
                    cape.AddLimb(knee, foot, 0.07f);
                    cape.Step(Down, air, knock, Dt);

                    Vec3[] chain = Chain(cape);
                    string what = "round " + round + " step " + step;
                    for (int i = 0; i < CapeSwing.Panels; i++) Assert.IsFalse(float.IsNaN(cape.Back(i) + cape.Aside(i)), what);
                    Assert.Greater(Outside(chain, 0.27f, 0f, 0.128f), 0f, what + ": his back");

                    // A foot folded up behind the cloth is not in front of it; else the leg is
                    if (foot.Z < -0.1f) continue;
                    for (int k = 0; k <= 4; k++)
                    {
                        Vec3 thigh = new Vec3(0.1f, 0f, 0f) + (knee - new Vec3(0.1f, 0f, 0f)) * (k * 0.25f);
                        Assert.Greater(Outside(chain, thigh.Y, thigh.Z, 0.075f), -0.002f, what + ": thigh " + k);
                    }
                }
            }
        }

        [Test]
        public void ItStaysOnTopOfTheSnow()
        {
            // Bent forward in a deep crouch, the hips a hand's breadth from the snow; and leaning back
            foreach (float lean in new[] { -30f, 0f, 25f, 60f, 85f })
            {
                float a = lean * MathF.PI / 180f;
                var up = new Vec3(0f, MathF.Cos(a), -MathF.Sin(a));     // the world's up, from a torso bent forward
                foreach (float height in new[] { 0.2f, 0.4f, 0.8f })
                {
                    var cape = new CapeSwing();
                    for (int i = 0; i < 120; i++)
                    {
                        cape.ClearStops();
                        cape.AddBack();
                        cape.SetSnow(up, height);
                        cape.Step(up * -1f, Vec3.Zero, Vec3.Zero, Dt);
                    }
                    Vec3[] chain = Chain(cape);
                    foreach (Vec3 p in chain)
                    {
                        Assert.Greater(height + Vec3.Dot(up, p), -0.01f, "leaning " + lean + " at " + height);
                    }
                }
            }
        }

        [Test]
        public void AKnock_SwingsIt_AndItComesToRest()
        {
            CapeSwing cape = Run(new CapeSwing(), Down, Vec3.Zero, 2f);
            float rest = cape.Back(2);
            cape.ClearStops();
            cape.AddBack();
            cape.Step(Down, Vec3.Zero, new Vec3(0f, 0f, 3f), Dt);
            Run(cape, Down, Vec3.Zero, 0.15f);
            Assert.Greater(cape.Back(2), rest + 10f, "he started off, it stays behind");
            Run(cape, Down, Vec3.Zero, 4f);
            Assert.AreEqual(rest, cape.Back(2), 1.5f);

            cape.Reset();
            Assert.AreEqual(0f, cape.Back(0));
        }

        [Test]
        public void TheCloth_IsTwoSkins_WholeAndOnItsJoints()
        {
            CapeSheet sheet = CapeArt.Build();
            Assert.LessOrEqual(sheet.TriangleCount, 360);
            Assert.AreEqual(sheet.Outside.Count, sheet.Inside.Count);
            int count = sheet.Vertices.Count;
            Assert.AreEqual(count, sheet.Normals.Count);
            Assert.AreEqual(count, sheet.First.Count);
            Assert.AreEqual(count, sheet.Second.Count);
            Assert.AreEqual(count, sheet.Blend.Count);
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(1f, sheet.Normals[i].Length, 0.001f);
                Assert.That(sheet.First[i], Is.InRange(0, CapeArt.Joints));
                Assert.That(sheet.Second[i], Is.InRange(0, CapeArt.Joints));
                Assert.That(sheet.Blend[i], Is.InRange(0f, 1f));
            }
            foreach (List<int> side in new[] { sheet.Outside, sheet.Inside })
            {
                for (int i = 0; i < side.Count; i += 3)
                {
                    Vec3 a = sheet.Vertices[side[i]], b = sheet.Vertices[side[i + 1]], c = sheet.Vertices[side[i + 2]];
                    Vec3 face = Vec3.Cross(b - a, c - a);
                    Assert.Greater(face.Length, 1e-7f);
                    Assert.Greater(Vec3.Dot(face, sheet.Normals[side[i]]), 0f, "drawn on the side it is lit from");
                    Assert.AreEqual(side == sheet.Outside, face.Z < 0f, "black behind, red in front");
                }
            }

            // At rest it is where it was made, and it clears his back
            var none = new float[CapeArt.Joints];
            List<Vec3> posed = CapeArt.Posed(sheet, none, none);
            for (int i = 0; i < count; i++) Assert.AreEqual(0f, (posed[i] - sheet.Vertices[i]).Length, 1e-4f);
            foreach (Vec3 v in posed)
            {
                if (v.Y < 0.4f) Assert.Greater(RiderBodyArt.Outside(RiderSocket.Torso, v, 1f), 0.005f, "off his back at " + v.Y);
            }
            Assert.AreEqual(sheet.TriangleCount, CapeArt.Still().TriangleCount);
        }
    }
}
