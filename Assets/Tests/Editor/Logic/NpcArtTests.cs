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
    /// matches how each archetype rides. Cloth and skin are matte, the business mogul keeps
    /// everything but his gold skis once he has been mugged, the ski patrol wear PATROL and no emblem,
    /// and anyone can be built on foot, in boots alone.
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

                // Up to ten riders at a time on WebGL, skinned on the CPU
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
                if (NpcArchetypes.Get(archetype).IsSeated) continue;   // ThePatrolsSnowmobile and TheSledders below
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
                    // The boot's sole stands on the board's deck, or on what it sits on
                    Assert.AreEqual(NpcRig.DeckHeight - NpcRig.AnkleHeight, min.Y, 0.01f, archetype.ToString());
                    Assert.Less(max.Z - min.Z, 0.5f, archetype + ": a boot, not a ski");
                }
            }
        }

        [Test]
        public void TheSkisAndBoard_AreFlat_OutToWhereTheyRestOnTheSnow()
        {
            // A rider rests on the snow at RestReach behind and ahead of its middle: under the
            // flat of the board, and of both skis wherever the inside one leads (the pose puts
            // it up to 6 cm ahead)
            const float lead = 0.06f;
            foreach (NpcArchetype archetype in Archetypes())
            {
                bool skier = NpcArchetypes.Get(archetype).IsSkier;
                float reach = NpcRig.RestReach(NpcArchetypes.Get(archetype).Style);
                ArtModel gear = NpcArt.BuildBone(archetype, skier ? NpcBone.FootL : NpcBone.Board);
                Assert.IsTrue(FlatBase(gear, out float back, out float front), archetype.ToString());

                float slack = skier ? lead : 0f;
                Assert.LessOrEqual(back, -reach - slack, archetype + ": the tail end");
                Assert.GreaterOrEqual(front, reach + slack, archetype + ": the nose end");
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

        // Each surface a body shows, by name, with the finish it is drawn in
        private static Dictionary<string, ArtPart> Finishes(ArtModel[] body)
        {
            var finishes = new Dictionary<string, ArtPart>();
            foreach (ArtModel model in body)
            {
                foreach (ArtPart part in model.Parts)
                {
                    if (part.Vertices.Count > 0 && !finishes.ContainsKey(part.Name)) finishes.Add(part.Name, part);
                }
            }
            return finishes;
        }

        // The lowest point of one bone's model, posed: its vertices put in the bone's frame
        private static float LowestOf(NpcPose pose, ArtModel[] body, NpcBone bone)
        {
            int b = (int)bone;
            Vec3 y = pose.Axis[b], z = pose.Front[b], x = Vec3.Cross(y, z), p = pose.Position[b];
            float lowest = float.MaxValue;
            foreach (ArtPart part in body[b].Parts)
            {
                foreach (Vec3 v in part.Vertices) lowest = Math.Min(lowest, (p + x * v.X + y * v.Y + z * v.Z).Y);
            }
            return lowest;
        }

        [Test]
        public void RidersCloth_IsMatte_OnlyGlassesAndGearShine()
        {
            var shiny = new HashSet<string> { "Skis", "Board", "Wood", "Lens", "Shades", "Mirror", "Hair", "Beard" };
            foreach (NpcArchetype archetype in Archetypes())
            {
                foreach (ArtPart part in Finishes(NpcArt.BuildBody(archetype)).Values)
                {
                    string what = archetype + " " + part.Name;
                    if (shiny.Contains(part.Name))
                    {
                        Assert.LessOrEqual(part.Smoothness, 0.9f, what);
                        continue;
                    }
                    Assert.LessOrEqual(part.Smoothness, 0.3f, what + ": cloth and skin are matte");
                    Assert.AreEqual(0f, part.Metallic, what + ": no metal in cloth");
                }
            }
        }

        [Test]
        public void TheBusinessMogul_WearsASuitAndTie_OnGoldSkis()
        {
            ArtModel[] body = NpcArt.BuildBody(NpcArchetype.BusinessMogul);
            Dictionary<string, ArtPart> finishes = Finishes(body);
            foreach (string name in new[] { "Suit", "Shirt", "Tie", "Shades", "Skis" }) Assert.IsTrue(finishes.ContainsKey(name), name);

            // The gold skis glow a little, enough to read by night, within the riders' limit
            ArtPart gold = finishes["Skis"];
            Assert.Greater(gold.Color.R, 0.9f);
            Assert.Greater(gold.Color.G, 0.7f);
            Assert.Less(gold.Color.B, 0.4f);
            Assert.That(Math.Max(gold.Emission.R, Math.Max(gold.Emission.G, gold.Emission.B)), Is.InRange(0.2f, 0.35f));

            // The flecks a mug knocks off are his gold, so they share the skis' material
            ArtPart flecks = NpcArt.GoldFinish();
            Assert.AreEqual(0, flecks.Vertices.Count);
            Assert.AreEqual(gold.Name, flecks.Name);
            Assert.AreEqual(gold.Color.R, flecks.Color.R);
            Assert.AreEqual(gold.Color.G, flecks.Color.G);
            Assert.AreEqual(gold.Color.B, flecks.Color.B);
            Assert.AreEqual(gold.Emission.R, flecks.Emission.R);
            Assert.AreEqual(gold.Smoothness, flecks.Smoothness);
            Assert.AreEqual(gold.Metallic, flecks.Metallic);

            // The white shirt is the brightest cloth; the suit is dark
            Assert.Greater(finishes["Shirt"].Color.G, 0.9f);
            Assert.Less(finishes["Suit"].Color.G, 0.3f);

            // He carries his briefcase in his left hand: riding, it hangs below that hand and clear of the snow
            foreach (float lean in new[] { -0.65f, 0f, 0.65f })
            {
                var pose = new NpcPose();
                pose.Solve(new NpcPoseInput { Style = NpcStyle.Skier, Crouch = 0.4f, Lean = lean });
                int f = (int)NpcBone.ForearmL;
                float hand = (pose.Position[f] + pose.Axis[f] * NpcRig.ForearmLength).Y;
                float left = LowestOf(pose, body, NpcBone.ForearmL);
                Assert.Less(left, hand - 0.25f, $"lean {lean}: the briefcase hangs from the left hand");
                Assert.Greater(left, 0.05f, $"lean {lean}: and clears the snow");
            }
        }

        [Test]
        public void Mugged_TheBusinessMogul_KeepsAllButHisSkis()
        {
            ArtModel[] skis = NpcArt.BuildBody(NpcArchetype.BusinessMogul);
            ArtModel[] none = NpcArt.BuildBody(NpcArchetype.BusinessMogul, NpcKit.NoSkis);
            Assert.AreEqual(NpcRig.BoneCount, none.Length);

            int triangles = 0;
            for (int b = 0; b < none.Length; b++)
            {
                triangles += none[b].TriangleCount;
                bool foot = b == (int)NpcBone.FootL || b == (int)NpcBone.FootR;
                if (foot) Assert.Less(none[b].TriangleCount, skis[b].TriangleCount, (NpcBone)b + " loses its ski");
                else Assert.AreEqual(skis[b].TriangleCount, none[b].TriangleCount, (NpcBone)b + " is unchanged");
            }
            Assert.That(triangles, Is.InRange(500, 1800));
            Assert.That(Finishes(none).Count, Is.InRange(5, NpcArt.MaxParts));

            // A boot alone: its sole on the snow, no ski under it
            Assert.IsTrue(Bounds(NpcArt.BuildBone(NpcArchetype.BusinessMogul, NpcBone.FootL, NpcKit.NoSkis), out Vec3 min, out Vec3 max));
            Assert.AreEqual(NpcRig.DeckHeight - NpcRig.AnkleHeight, min.Y, 0.01f, "the sole");
            Assert.Less(max.Z - min.Z, 0.5f, "a boot, not a ski");

            // Every roaming skier loses only its skis to the flag
            for (int i = 0; i < NpcArchetypes.RoamingCount; i++)
            {
                var archetype = (NpcArchetype)i;
                if (!NpcArchetypes.Get(archetype).IsSkier) continue;
                Assert.Less(NpcArt.BuildBone(archetype, NpcBone.FootL, NpcKit.NoSkis).TriangleCount,
                    NpcArt.BuildBone(archetype, NpcBone.FootL).TriangleCount, archetype.ToString());
            }
        }

        [Test]
        public void ThePatrolsSnowmobile_IsAllOnTheBoardBone_WithABeaconAndAFlag()
        {
            ArtModel[] body = NpcArt.BuildBody(NpcArchetype.PatrolSled);
            Assert.IsTrue(Bounds(body[(int)NpcBone.Board], out Vec3 min, out Vec3 max));
            Assert.AreEqual(0f, min.Y, 0.01f, "it stands on the snow");
            Assert.AreEqual(-NpcRig.SledTail, min.Z, 0.05f, "its tail");
            Assert.AreEqual(NpcRig.SledNose, max.Z, 0.1f, "its nose, or its skis' tips");
            Assert.AreEqual(NpcRig.SledHalfWidth, max.X, 0.03f);
            Assert.AreEqual(-NpcRig.SledHalfWidth, min.X, 0.03f);
            Assert.Greater(max.Y, NpcRig.SledGripY, "the bars");

            // The beacon's lamp shines to one side, so it is seen to turn; both lamps glow within the limit
            Dictionary<string, ArtPart> finishes = Finishes(body);
            Assert.Greater(finishes["Beacon"].Emission.R, 0.25f);
            Assert.Greater(finishes["Lamp"].Emission.R, 0.25f);
            Assert.Greater(body[(int)NpcBone.PoleR].TriangleCount, 0, "the beacon");
            Assert.IsTrue(Bounds(body[(int)NpcBone.PoleL], out Vec3 foot, out Vec3 top));
            Assert.AreEqual(0f, foot.Y, 0.02f, "the flag's pole starts at its foot");
            Assert.Greater(top.Y, 0.8f);
            Assert.Less(foot.Z, -0.3f, "and the flag flies back");
        }

        [Test]
        public void TheSledders_SledsAreAllOnTheBoardBone_WhereTheirRigSays()
        {
            for (int i = 0; i < NpcArchetypes.Count; i++)
            {
                var archetype = (NpcArchetype)i;
                NpcArchetypeInfo info = NpcArchetypes.Get(archetype);
                if (!info.IsSledder) continue;
                ArtModel[] body = NpcArt.BuildBody(archetype);
                Assert.AreEqual(0, body[(int)NpcBone.PoleL].TriangleCount + body[(int)NpcBone.PoleR].TriangleCount, archetype + ": no poles");
                Assert.IsTrue(Bounds(body[(int)NpcBone.Board], out Vec3 min, out Vec3 max));
                Assert.AreEqual(0f, min.Y, 0.012f, archetype + " lies on the snow");
                Assert.AreEqual(-min.X, max.X, 0.03f, archetype + ": as wide either side");
                float half = info.Style == NpcStyle.Sled ? NpcRig.SledRunnerX : info.Style == NpcStyle.Tube ? NpcRig.TubeRing + NpcRig.TubeThick : NpcRig.TobogganHalfWidth;
                Assert.That(max.X, Is.InRange(half, half + 0.07f), archetype.ToString());

                // The heights the hands hold on at are the rope's or the handles'
                float hold = info.Style == NpcStyle.Sled ? NpcRig.SledRopeY : info.Style == NpcStyle.Tube ? NpcRig.TubeHandleY : NpcRig.TobogganRopeY;
                Assert.GreaterOrEqual(max.Y, hold - 0.03f, archetype.ToString());
            }

            // The child in front of the toboggan has a face, and mittens up over its head
            Assert.IsTrue(Bounds(NpcArt.BuildBone(NpcArchetype.TobogganPair, NpcBone.Board), out _, out Vec3 top));
            Assert.Greater(top.Y, 0.65f);
            Assert.IsTrue(Finishes(new[] { NpcArt.BuildBone(NpcArchetype.TobogganPair, NpcBone.Board) }).ContainsKey("Skin"));
        }

        [Test]
        public void ThePatrol_WearsAPlainOrangeJacket_WithLettersOnTheBack_AndNoRedEmblem()
        {
            foreach (NpcArchetype archetype in new[] { NpcArchetype.PatrolSkier, NpcArchetype.PatrolSled })
            {
                ArtModel torso = NpcArt.BuildBone(archetype, NpcBone.Torso);
                int letters = 0;
                foreach (ArtPart part in torso.Parts)
                {
                    if (part.Name != "White") continue;
                    for (int i = 0; i + 2 < part.Vertices.Count; i += 3)
                    {
                        // Flat on the back, up at the shoulders
                        if (part.Normals[i].Z < -0.99f && part.Vertices[i].Y > 0.3f) letters++;
                    }
                }
                Assert.Greater(letters, 40, archetype + ": PATROL on the back");

                foreach (ArtPart part in Finishes(NpcArt.BuildBody(archetype)).Values)
                {
                    bool red = part.Color.R > 0.6f && part.Color.G < 0.3f && part.Color.B < 0.3f;
                    Assert.IsFalse(red, archetype + " " + part.Name + ": no red on the patrol, so nothing reads as a red cross");
                }
            }
        }

        [Test]
        public void OnFoot_AnyoneIsInBootsAlone()
        {
            foreach (NpcArchetype archetype in Archetypes())
            {
                ArtModel[] riding = NpcArt.BuildBody(archetype), foot = NpcArt.BuildBody(archetype, NpcKit.OnFoot);
                int triangles = 0;
                for (int b = 0; b < foot.Length; b++) triangles += foot[b].TriangleCount;
                Assert.That(triangles, Is.InRange(500, 1400), archetype.ToString());
                Assert.LessOrEqual(Finishes(foot).Count, NpcArt.MaxParts, archetype.ToString());

                Assert.AreEqual(0, foot[(int)NpcBone.PoleL].TriangleCount, archetype + ": no pole or flag");
                Assert.AreEqual(0, foot[(int)NpcBone.PoleR].TriangleCount, archetype + ": no pole or beacon");
                Assert.AreEqual(0, foot[(int)NpcBone.Board].TriangleCount, archetype + ": no board or machine");
                foreach (NpcBone bone in new[] { NpcBone.Torso, NpcBone.Head, NpcBone.UpperArmL, NpcBone.ShinR, NpcBone.ThighL })
                {
                    Assert.AreEqual(riding[(int)bone].TriangleCount, foot[(int)bone].TriangleCount, archetype + " " + bone + " is the same");
                }

                Assert.IsTrue(Bounds(foot[(int)NpcBone.FootL], out Vec3 min, out Vec3 max));
                Assert.AreEqual(-NpcPose.SitAnkleHeight, min.Y, 0.01f, archetype + ": the sole, where the poses put the floor");
                Assert.Less(max.Z - min.Z, 0.5f, archetype + ": a boot, not a ski");
            }
        }
    }
}
