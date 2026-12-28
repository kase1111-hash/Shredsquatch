using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The camp by the race's start and the gate: what stands there fits its ground, stands in nothing else's way, and costs little to draw.</summary>
    [TestFixture]
    public class SledCampTests
    {
        private static IEnumerable<SledCampThing> All()
        {
            for (int i = 0; i < SledCamp.Things; i++) yield return (SledCampThing)i;
        }

        private static IEnumerable<(string name, LightShowModel model, int most)> Pieces(bool light)
        {
            foreach (SledCampThing thing in All())
            {
                int most = thing == SledCampThing.Tent ? 1300 : thing == SledCampThing.Mat ? 120 : 850;
                yield return (thing.ToString(), SledCamp.Model(thing, light), light ? most * 3 / 4 : most);
            }
            yield return ("cast", SledCampArt.Cast(light), light ? 180 : 360);
            yield return ("post", SledCampArt.GatePost(light), light ? 300 : 450);
            yield return ("cloth", SledCampArt.GateCloth(DogRaceText.StartTitle, 7.8f, light), 1300);
        }

        [Test]
        public void EveryPiece_IsWithinItsBudget_AndWhole()
        {
            foreach (bool light in new[] { false, true })
            {
                int all = 0;
                foreach ((string name, LightShowModel m, int most) in Pieces(light))
                {
                    string who = name + (light ? ", light" : "");
                    all += m.Triangles;
                    Assert.That(m.Triangles, Is.InRange(20, most), who);
                    Assert.AreEqual(m.Vertices.Length, m.Normals.Length, who);
                    foreach (Vec3 v in m.Vertices) Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z) || float.IsInfinity(v.X + v.Y + v.Z), who);
                    foreach (Vec3 n in m.Normals) Assert.AreEqual(1f, n.Length, 0.02f, who);
                    Assert.Greater(m.Max.Y, 0f, who + " is over the snow");
                }
                Assert.Less(all, light ? 5000 : 7500);
            }
        }

        [Test]
        public void TheCamp_FitsItsGround_AndNothingStandsInAnything()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                DogRacePlace at = DogRaceStart.At(seed * 131, seed % 3, seed % 5 - 2);
                var solids = new List<(SledCampThing thing, double u, double v, double r)>();
                foreach (SledCampThing thing in All())
                {
                    SledCamp.Place(at, thing, out double x, out double z, out double yaw);
                    double u = (x - at.MiddleX) * at.Side, v = z - at.StartZ;
                    Assert.IsFalse(double.IsNaN(yaw), thing.ToString());
                    LightShowModel m = SledCamp.Model(thing, false);
                    double sin = Math.Sin(yaw), cos = Math.Cos(yaw);
                    foreach (Vec3 p in m.Vertices)
                    {
                        double pu = (x + p.X * cos + p.Z * sin - at.MiddleX) * at.Side, pv = v - p.X * sin + p.Z * cos;
                        Assert.That(pu, Is.InRange(DogRaceStart.MatInner - 0.8, DogRaceStart.CampOuter), thing + " across");
                        Assert.That(pv, Is.InRange(0.0, DogRaceStart.CampV1), thing + " down");
                        // The outermost sled, half a metre to either side of its middle, does not even touch the snow heaped round the board
                        Assert.Greater(pu - (DogRaceWay.Bank + 2 * DogRaceWay.Beside), 1.3, thing + " beside the outermost sled");
                    }
                    if (thing == SledCampThing.Mat)
                    {
                        Assert.IsTrue(at.OnTheMat(x, z + 2.5), "the carpet lies on the mat");
                        continue;
                    }
                    if (thing == SledCampThing.Board) continue;
                    double reach = thing == SledCampThing.Tent ? 1.9 : thing == SledCampThing.Wreck ? 1.0 : 0.55;
                    Assert.Greater(u - reach, DogRaceStart.MatOuter, thing + " is off the mat");
                    foreach ((SledCampThing thing, double u, double v, double r) other in solids)
                    {
                        double away = Math.Sqrt((u - other.u) * (u - other.u) + (v - other.v) * (v - other.v));
                        Assert.Greater(away, reach + other.r, thing + " and " + other.thing);
                    }
                    solids.Add((thing, u, v, reach));
                }
            }
        }

        [Test]
        public void TheTwoWhoAreHurt_FaceWhoeverStopsOnTheMat()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                DogRacePlace at = DogRaceStart.At(seed * 131, seed % 3, 0);
                foreach (SledCampThing thing in new[] { SledCampThing.Seat, SledCampThing.Blanket })
                {
                    SledCamp.Place(at, thing, out double x, out double z, out double yaw);
                    double toX = at.Out(60.7) - x, toZ = at.StartZ + 17 - z, length = Math.Sqrt(toX * toX + toZ * toZ);
                    Assert.Greater((toX * Math.Sin(yaw) + toZ * Math.Cos(yaw)) / length, 0.8, thing.ToString());
                }
            }
        }

        [Test]
        public void TheGate_IsWideEnough_OverEveryLapsLine()
        {
            var settings = new TerrainFeatureSettings();
            for (int k = 0; k < 6; k++)
            {
                int seed = 42 + 1013 * k;
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    DogRacePlace at = DogRaceStart.At(seed, cycle, 0);
                    double half = 0.5 * (DogRaceStart.GateOuter - DogRaceStart.GateInner);
                    while (!DogRaceLine.Prepare(seed, settings, 0, at.StartZ)) { }
                    Assert.IsTrue(DogRaceStart.GateAt(seed, settings, at, cycle == 0, out double x, out double z));

                    // At the start each leaves its own place in the row; after that they come as they like
                    int last = cycle == 0 ? 1 : DogRaceWay.LastColumn;
                    for (int column = DogRaceWay.FirstColumn; column <= last; column++)
                    {
                        Assert.Less(Math.Abs(DogRaceLine.XAt(seed, settings, 0, z, column) - x), half - 1.3, $"seed {seed}, cycle {cycle}, column {column}");
                    }
                    if (cycle == 0) Assert.Less(Math.Abs(at.RiderX - x), half - 1.3);
                }
            }
            Assert.Greater(SledCampArt.GateHeight - SledCampArt.ClothHeight, 2.9f, "nobody on a sled ducks under it");
        }

        [Test]
        public void HerLegInTheCast_IsAsLongAsTheOther_AndLiesOnItsBox()
        {
            NpcPose.CastLeg(out Vec3 hip, out Vec3 knee, out Vec3 ankle);
            Assert.AreEqual(NpcRig.ThighLength, (knee - hip).Length, 0.005f);
            Assert.AreEqual(NpcRig.ShinLength, (ankle - knee).Length, 0.005f);
            Assert.AreEqual(NpcPose.CastAnkle, ankle.Y, 0.001f);
            Assert.Greater(Vec3.Dot((knee - hip).Normalized(), (ankle - knee).Normalized()), 0.95f, "straight");

            var pose = new NpcPose();
            foreach (NpcGesture gesture in new[] { NpcGesture.None, NpcGesture.Wave, NpcGesture.Talk, NpcGesture.Cheer })
            {
                pose.SolveCast(new NpcPoseInput { Gesture = gesture, GestureWeight = 1f, GestureSide = 1f, Time = 0.3f, LookYaw = 0.4f });
                Assert.AreEqual(0f, (pose.Position[(int)NpcBone.ThighL] - hip).Length, 0.02f, "the leg stays where the cast is: " + gesture);
                Assert.AreEqual(0f, (pose.Position[(int)NpcBone.ShinL] - knee).Length, 0.02f, gesture.ToString());
                for (int b = 0; b < NpcRig.BoneCount; b++) Assert.Greater(pose.Position[b].Y, -0.02f, (NpcBone)b + " is under the snow: " + gesture);
            }
        }
    }
}
