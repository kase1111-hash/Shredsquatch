using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>The rescue's models are small enough for a phone and fit what they are for, and the flare's smoke stays in its buffers.</summary>
    [TestFixture]
    public class RescueArtTests
    {
        [Test]
        public void Models_KeepToTheirBudgets()
        {
            foreach ((ArtModel model, int triangles, int parts) in new[]
            {
                (RescueArt.Sled(true), 300, 6), (RescueArt.Sled(false), 220, 4), (RescueArt.CrossedSkis(), 120, 3),
                (RescueArt.Flare(), 140, 3), (RescueArt.Hut(), 420, 8), (RescueArt.LineFlag(), 40, 1)
            })
            {
                Assert.LessOrEqual(model.TriangleCount, triangles, model.Name);
                Assert.LessOrEqual(model.Parts.Count, parts, model.Name);
                foreach (ArtPart part in model.Parts)
                {
                    foreach (Vec3 v in part.Vertices) Assert.IsFalse(float.IsNaN(v.X + v.Y + v.Z), model.Name + " " + part.Name);
                }
            }
        }

        [Test]
        public void TheSled_HoldsAPatientFromHeadToBoots()
        {
            Assert.Greater(RescueArt.SledBack, NpcPose.LieHead);
            Assert.Greater(RescueArt.SledFront, NpcPose.LieFeet);
            Assert.Greater(RescueArt.RingZ, RescueArt.SledFront, "the rope is tied ahead of the nose");
            Assert.Greater(SledTow.Lag - RescueArt.RingZ, 1.5, "and the rider's board is clear of it");
        }

        [Test]
        public void EveryPatient_LiesDownWell()
        {
            foreach (NpcArchetype kind in new[]
            {
                NpcArchetype.OldTimer, NpcArchetype.PowderBro, NpcArchetype.LodgeSnob, NpcArchetype.HotDogger,
                NpcArchetype.RetroRacer, NpcArchetype.Instructor, NpcArchetype.Rival
            })
            {
                Assert.IsTrue(NpcArt.LiesFlat(kind), kind.ToString());
            }
        }

        [Test]
        public void TheHutsRoof_IsOverItsWalls_AndShallowEnoughToRide()
        {
            var roofs = new List<CliffArt.RockCollider>();
            RescueArt.HutRoofs(roofs);
            Assert.AreEqual(2, roofs.Count);
            foreach (CliffArt.RockCollider roof in roofs)
            {
                Assert.Greater(roof.HalfSize.X, RescueArt.HutHalfX);
                Assert.Greater(roof.Up.Y, 0.82f);
                Assert.Greater(roof.Centre.Y, RescueArt.HutWall);
            }
        }

        [Test]
        public void TheSmoke_StaysInItsBuffers_AndRisesOverTheFlare()
        {
            var mesh = new SoftMesh(FlareSmoke.Vertices, FlareSmoke.Indices);
            foreach (float far in new[] { 5f, 60f, 480f })
            {
                foreach (float age in new[] { 0f, 1f, FlareSmoke.Seconds, 400f })
                {
                    foreach (int puffs in new[] { FlareSmoke.LightPuffs, FlareSmoke.Puffs })
                    {
                        var eye = new SoftEye
                        {
                            Position = new Vec3(0f, 2f, -far), Right = new Vec3(1f, 0f, 0f), Up = Vec3.Up, Forward = new Vec3(0f, 0f, 1f),
                            TanHalfFov = 0.7f, Aspect = 1.6f
                        };
                        mesh.Clear();
                        FlareSmoke.Draw(mesh, in eye, Vec3.Zero, age, 2f, 1f, 1f, 300f, puffs);
                        Assert.LessOrEqual(mesh.VertexCount, FlareSmoke.Vertices);
                        Assert.LessOrEqual(mesh.IndexCount, FlareSmoke.Indices);
                        if (age < FlareSmoke.Seconds) continue;

                        float top = float.MinValue;
                        for (int i = 0; i < mesh.VertexCount; i++)
                        {
                            Assert.IsFalse(float.IsNaN(mesh.Vertices[i].X + mesh.Vertices[i].Y + mesh.Vertices[i].Z));
                            top = Math.Max(top, mesh.Vertices[i].Y);
                        }
                        Assert.Greater(top, far > 300f ? 8f : 25f, "seen from " + far + " m");
                    }
                }
            }
            mesh.Clear();
            FlareSmoke.Draw(mesh, default, Vec3.Zero, 20f, 0f, 1f, 0f, 300f, FlareSmoke.Puffs);
            Assert.AreEqual(0, mesh.IndexCount, "out");
        }
    }
}
