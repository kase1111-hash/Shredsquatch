using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The riders' toy bodies: one model per bone in that bone's own space, a handful of bright
    /// surfaces each (one material apiece in the game), a small triangle budget, and gear that
    /// matches how each archetype rides.
    /// </summary>
    [TestFixture]
    public class NpcArtTests
    {
        private static IEnumerable<NpcArchetype> Archetypes()
        {
            for (int i = 0; i < NpcArchetypes.Count; i++) yield return (NpcArchetype)i;
        }

        private static bool Bounds(ArtModel model, out Vec3 min, out Vec3 max)
        {
            return model.Bounds(out min, out max);
        }

        [Test]
        public void EveryArchetype_IsAFewSurfaces_WithOneFinishEach()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                ArtModel[] body = NpcArt.BuildBody(archetype);
                Assert.AreEqual(NpcRig.BoneCount, body.Length);

                var finishes = new Dictionary<string, ArtPart>();
                foreach (ArtModel model in body)
                {
                    foreach (ArtPart part in model.Parts)
                    {
                        if (part.Vertices.Count == 0) continue;
                        if (!finishes.TryGetValue(part.Name, out ArtPart first))
                        {
                            finishes.Add(part.Name, part);
                            continue;
                        }

                        string what = archetype + " " + part.Name;
                        Assert.AreEqual(first.Color.R, part.Color.R, 1e-6f, what);
                        Assert.AreEqual(first.Color.G, part.Color.G, 1e-6f, what);
                        Assert.AreEqual(first.Color.B, part.Color.B, 1e-6f, what);
                        Assert.AreEqual(first.Emission.R, part.Emission.R, 1e-6f, what);
                        Assert.AreEqual(first.Smoothness, part.Smoothness, 1e-6f, what);
                        Assert.AreEqual(first.Metallic, part.Metallic, 1e-6f, what);
                    }
                }

                Assert.GreaterOrEqual(finishes.Count, 5, archetype + " needs some colour");
                Assert.LessOrEqual(finishes.Count, NpcArt.MaxParts, archetype + ": one material per surface");
            }
        }

        [Test]
        public void Bodies_StayWithinAToyBudget_AndAreWellFormed()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                int triangles = 0;
                foreach (ArtModel model in NpcArt.BuildBody(archetype))
                {
                    triangles += model.TriangleCount;
                    foreach (ArtPart part in model.Parts)
                    {
                        Assert.AreEqual(0, part.Vertices.Count % 3, model.Name);
                        Assert.AreEqual(part.Vertices.Count, part.Normals.Count, model.Name);
                        foreach (Vec3 n in part.Normals) Assert.AreEqual(1f, n.Length, 1e-2f, model.Name);
                        foreach (Vec3 v in part.Vertices)
                        {
                            Assert.IsFalse(float.IsNaN(v.X) || float.IsNaN(v.Y) || float.IsNaN(v.Z), model.Name);
                            Assert.Less(v.Length, 1.4f, model.Name + ": geometry stays near its bone");
                        }

                        // Bright, saturated toy colours; a soft glow at most (no HDR on WebGL)
                        foreach (float c in new[] { part.Color.R, part.Color.G, part.Color.B })
                        {
                            Assert.That(c, Is.InRange(0f, 1f), part.Name);
                        }
                        foreach (float e in new[] { part.Emission.R, part.Emission.G, part.Emission.B })
                        {
                            Assert.That(e, Is.InRange(0f, 0.35f), part.Name);
                        }
                        Assert.That(part.Smoothness, Is.InRange(0f, 1f), part.Name);
                        Assert.That(part.Metallic, Is.InRange(0f, 1f), part.Name);
                    }
                }

                // Four riders at a time on WebGL, skinned on the CPU
                Assert.That(triangles, Is.InRange(500, 1800), archetype.ToString());
            }
        }

        [Test]
        public void Skiers_CarryPoles_BoardersRideABoard()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                ArtModel[] body = NpcArt.BuildBody(archetype);
                bool skier = NpcArchetypes.Get(archetype).IsSkier;
                int poleL = body[(int)NpcBone.PoleL].TriangleCount;
                int poleR = body[(int)NpcBone.PoleR].TriangleCount;
                int board = body[(int)NpcBone.Board].TriangleCount;

                if (skier)
                {
                    Assert.Greater(poleL, 0, archetype.ToString());
                    Assert.Greater(poleR, 0, archetype.ToString());
                    Assert.AreEqual(0, board, archetype.ToString());

                    // The pole hangs from the grip at its origin down its whole length
                    Assert.IsTrue(Bounds(body[(int)NpcBone.PoleL], out Vec3 min, out Vec3 max));
                    Assert.AreEqual(-NpcRig.PoleLength, min.Y, 0.01f, archetype.ToString());
                    Assert.That(max.Y, Is.InRange(0f, 0.15f), archetype.ToString());
                }
                else
                {
                    Assert.AreEqual(0, poleL, archetype.ToString());
                    Assert.AreEqual(0, poleR, archetype.ToString());
                    Assert.Greater(board, 0, archetype.ToString());

                    // The board lies on the snow under the bone, about as long and wide as the rig says
                    Assert.IsTrue(Bounds(body[(int)NpcBone.Board], out Vec3 min, out Vec3 max));
                    Assert.AreEqual(0f, min.Y, 0.01f, archetype.ToString());
                    Assert.AreEqual(NpcRig.BoardLength, max.Z - min.Z, 0.1f, archetype.ToString());
                    Assert.AreEqual(NpcRig.BoardWidth, max.X - min.X, 0.02f, archetype.ToString());
                }

                // Everyone has a body, a head, arms and legs
                foreach (NpcBone bone in new[] { NpcBone.Torso, NpcBone.Head, NpcBone.UpperArmL, NpcBone.ForearmR,
                    NpcBone.ThighL, NpcBone.ShinR, NpcBone.FootL, NpcBone.FootR })
                {
                    Assert.Greater(body[(int)bone].TriangleCount, 0, $"{archetype} {bone}");
                }
            }
        }

        [Test]
        public void Boots_AndSkis_SitOnTheSnow()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                ArtModel foot = NpcArt.BuildBone(archetype, NpcBone.FootL);
                Assert.IsTrue(Bounds(foot, out Vec3 min, out Vec3 max));

                if (NpcArchetypes.Get(archetype).IsSkier)
                {
                    // The ski's base is the ankle's height below the ankle: on the snow
                    Assert.AreEqual(-NpcRig.AnkleHeight, min.Y, 0.02f, archetype.ToString());
                    Assert.AreEqual(NpcRig.SkiLength, max.Z - min.Z, 0.2f, archetype.ToString());
                }
                else
                {
                    // The boot's sole stands on the board's deck
                    Assert.AreEqual(NpcRig.DeckHeight - NpcRig.AnkleHeight, min.Y, 0.01f, archetype.ToString());
                    Assert.Less(max.Z - min.Z, 0.5f, archetype + ": a boot, not a ski");
                }
            }
        }

        [Test]
        public void TheSkisAndBoard_AreFlat_OutToWhereTheyRestOnTheSnow()
        {
            // A rider rests on the snow at GearReach behind and ahead of its middle: under the
            // flat of the board, and of both skis wherever the inside one leads (the pose puts
            // it up to 6 cm ahead)
            const float lead = 0.06f;
            foreach (NpcArchetype archetype in Archetypes())
            {
                bool skier = NpcArchetypes.Get(archetype).IsSkier;
                ArtModel gear = NpcArt.BuildBone(archetype, skier ? NpcBone.FootL : NpcBone.Board);
                Assert.IsTrue(FlatBase(gear, out float back, out float front), archetype.ToString());

                float slack = skier ? lead : 0f;
                Assert.LessOrEqual(back, -NpcRig.GearReach - slack, archetype + ": the tail end");
                Assert.GreaterOrEqual(front, NpcRig.GearReach + slack, archetype + ": the nose end");
            }
        }

        // How far back and forward the lowest face of a model runs: its base on the snow
        private static bool FlatBase(ArtModel model, out float back, out float front)
        {
            back = float.MaxValue;
            front = float.MinValue;
            if (!Bounds(model, out Vec3 min, out _)) return false;

            foreach (ArtPart part in model.Parts)
            {
                foreach (Vec3 v in part.Vertices)
                {
                    if (v.Y > min.Y + 0.002f) continue;
                    back = Math.Min(back, v.Z);
                    front = Math.Max(front, v.Z);
                }
            }
            return front >= back;
        }

        [Test]
        public void TheGear_RestsOnTheSnow_TouchingItAndNeverSunkIn()
        {
            float[] heights = { -0.3f, -0.05f, 0f, 0.02f, 0.2f };
            foreach (float back in heights)
            {
                foreach (float middle in heights)
                {
                    foreach (float front in heights)
                    {
                        foreach (float climb in new[] { -0.25f, -0.03f, 0f, 0.1f })
                        {
                            // How high the tail end, the middle and the nose end sit over the snow under each
                            float rest = NpcRig.RestHeight(back, middle, front, climb, 99f);
                            float lowest = Math.Min(rest - climb - back, Math.Min(rest - middle, rest + climb - front));
                            string what = $"snow {back}/{middle}/{front} climb {climb}";
                            Assert.AreEqual(0f, lowest, 1e-5f, what + ": one end touches, none sinks in");
                        }
                    }
                }
            }

            // Down a slope it is tilted to, every point touches
            Assert.AreEqual(5f, NpcRig.RestHeight(5.2f, 5f, 4.8f, -0.2f, 0f), 1e-5f);

            // Snow that was not found is left out; with none found, the fallback
            Assert.AreEqual(0.3f, NpcRig.RestHeight(float.NaN, 0.3f, float.NaN, 0.1f, 9f), 1e-6f);
            Assert.AreEqual(0.5f, NpcRig.RestHeight(0.4f, float.NaN, float.NaN, 0.1f, 9f), 1e-6f);
            Assert.AreEqual(9f, NpcRig.RestHeight(float.NaN, float.NaN, float.NaN, 0.1f, 9f));
        }

        [Test]
        public void Limbs_RunAlongTheirBones_FromJointToJoint()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                Check(archetype, NpcBone.ThighL, NpcRig.ThighLength);
                Check(archetype, NpcBone.ShinR, NpcRig.ShinLength);
                Check(archetype, NpcBone.UpperArmL, NpcRig.UpperArmLength);
                Check(archetype, NpcBone.ForearmR, NpcRig.ForearmLength);

                // A big toy head on top of the neck
                Assert.IsTrue(Bounds(NpcArt.BuildBone(archetype, NpcBone.Head), out Vec3 min, out Vec3 max));
                Assert.Greater(max.Y - min.Y, 2f * NpcRig.HeadRadius, archetype.ToString());
                Assert.That(min.Y, Is.InRange(-0.12f, 0.06f), archetype + ": the head sits on the neck");
            }
        }

        private static void Check(NpcArchetype archetype, NpcBone bone, float length)
        {
            Assert.IsTrue(Bounds(NpcArt.BuildBone(archetype, bone), out Vec3 min, out Vec3 max));
            string what = archetype + " " + bone;
            Assert.LessOrEqual(min.Y, 0.05f * length, what + " starts at its joint");
            Assert.GreaterOrEqual(max.Y, 0.9f * length, what + " reaches the next joint");
            Assert.Less(max.Y, length + 0.12f, what + " stops at the next joint");
            Assert.Less(Math.Max(max.X - min.X, max.Z - min.Z), 0.3f, what + " is a limb, not a slab");
        }
    }
}
