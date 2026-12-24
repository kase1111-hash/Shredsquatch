using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The light show's models and their lights: every kind within the ground the layout gives it, a chunk within its triangles and draws wherever
    /// the show begins in it, one picture of colours for all of it, and lights that chase, blink and breathe without a jump.
    /// </summary>
    [TestFixture]
    public class LightShowArtTests
    {
        private static readonly LightShowKind[] Kinds = (LightShowKind[])Enum.GetValues(typeof(LightShowKind));

        [Test]
        public void EveryKind_KeepsToItsGround_AndStandsOnTheSnow()
        {
            foreach (LightShowKind kind in Kinds)
            {
                LightShowItem.Footprint(kind, out float wide, out float deep, out float high);
                for (int variant = 0; variant < LightShowArt.Variants(kind); variant++)
                {
                    foreach (bool light in new[] { false, true })
                    {
                        LightShowModel m = LightShowArt.Model(kind, variant, light);
                        string who = $"{kind} {variant} light {light}: {m.Min.X:0.0}..{m.Max.X:0.0}, {m.Min.Y:0.0}..{m.Max.Y:0.0}, {m.Min.Z:0.0}..{m.Max.Z:0.0}";
                        Assert.LessOrEqual(Math.Max(-m.Min.X, m.Max.X), wide + 0.01f, who);
                        Assert.LessOrEqual(Math.Max(-m.Min.Z, m.Max.Z), deep + 0.01f, who);
                        Assert.LessOrEqual(m.Max.Y, high + 0.01f, who);
                        Assert.LessOrEqual(m.Min.Y, 0.12f, who + ": it hangs in the air");
                        Assert.AreEqual(m.Triangles, m.Cells.Length);
                        Assert.AreEqual(m.Triangles * 3, m.Vertices.Length);
                        Assert.Greater(m.Lamps.Length, 0, who + ": nothing here is dark");
                        Assert.IsTrue(m.Lamps.All(l => l.Size > 0.15f && l.Size < 14f && LightShowPalette.IsLight(l.Cell)), who);
                        Assert.IsTrue(m.Vertices.Concat(m.Normals).All(v => !float.IsNaN(v.X + v.Y + v.Z) && !float.IsInfinity(v.X + v.Y + v.Z)), who);
                    }
                    Assert.LessOrEqual(LightShowArt.Model(kind, variant, true).Triangles, LightShowArt.Model(kind, variant, false).Triangles, kind.ToString());
                }
                Assert.AreSame(LightShowArt.Model(kind, 0, false), LightShowArt.Model(kind, LightShowArt.Variants(kind), false), "looks go round");
            }
            Assert.GreaterOrEqual(LightShowArt.Model(LightShowKind.GiantTree, 0, false).Max.Y, 25f, "a tree to steer by");
            Assert.AreEqual(15f, LightShowArt.Model(LightShowKind.StripedPole, 0, false).Max.Y, 1f);
            Assert.Greater(LightShowArt.Model(LightShowKind.Nutcracker, 0, false).Max.Y, 8f, "as tall as a house");
        }

        [Test]
        public void TheArches_LeaveTheDriveOpen()
        {
            foreach (LightShowKind kind in new[] { LightShowKind.Gate, LightShowKind.Hoop, LightShowKind.SnowflakeArch, LightShowKind.PoleArch, LightShowKind.LastArch })
            {
                for (int variant = 0; variant < LightShowArt.Variants(kind); variant++)
                {
                    foreach (Vec3 v in LightShowArt.Model(kind, variant, false).Vertices)
                    {
                        // A rider in the air over a small jump still goes under it, and beside the middle too
                        double clear = 4.8;
                        if (kind == LightShowKind.Hoop) clear = 7 * Math.Sqrt(Math.Max(0, 1 - v.X * v.X / 64)) - 1.4;
                        // The snowflake stands on two slanting arms: over the drive's middle they are twice a rider's height up, at its very edges still over their head
                        if (kind == LightShowKind.SnowflakeArch) clear = Math.Abs(v.X) > 6 ? 2.6 : 4.2;
                        if (Math.Abs(v.X) < LightShowLayout.DriveHalf) Assert.Greater(v.Y, Math.Min(4.8, clear), $"{kind} {variant}: something at {v.X:0.0}, {v.Y:0.0}");
                    }
                }
            }
        }

        // Wherever the section begins in the rows of chunks, which is another place in every lap
        [Test]
        public void AChunk_KeepsWithinItsTriangles_AndItsDraws()
        {
            var items = new List<LightShowItem>();
            foreach (bool light in new[] { false, true })
            {
                int most = 0, draws = 0;
                string worst = null;
                for (int seed = 1; seed <= 60; seed++)
                {
                    for (int cycle = 0; cycle < 6; cycle++)
                    {
                        for (int lane = -1; lane <= 1; lane++)
                        {
                            double top = CourseMap.SectionStart(CourseSection.LightShow, cycle);
                            for (double z = Math.Floor((top + 128) / 256) * 256 - 128; z < top + CourseMap.LightShowLength; z += 256)
                            {
                                items.Clear();
                                LightShowLayout.ItemsInRect(seed, lane * 256 - 128, z, lane * 256 + 128, z + 256, light, items);
                                int triangles = 0, own = 1;
                                foreach (LightShowItem item in items)
                                {
                                    triangles += LightShowArt.Model(item.Kind, item.Variant, light).Triangles;
                                    if (item.Bursts || LightShowArt.IsShared(item.Kind)) own++;
                                    // Its two cogs and what lies on its belt
                                    if (item.Kind == LightShowKind.Workshop)
                                    {
                                        own += 3;
                                        triangles += LightShowArt.Cog(false).Triangles + LightShowArt.Cog(true).Triangles + LightShowArt.BeltGifts().Triangles;
                                    }
                                }
                                draws = Math.Max(draws, own);
                                if (triangles <= most) continue;
                                most = triangles;
                                worst = $"seed {seed} cycle {cycle} lane {lane} from {z - top:0}: " + string.Join(", ", items.GroupBy(i => i.Kind).Select(g => $"{g.Count()} {g.Key}"));
                            }
                        }
                    }
                }
                Assert.LessOrEqual(most, light ? LightShowArt.LightMostTriangles : LightShowArt.MostTriangles, $"light {light}: {worst}");
                Assert.LessOrEqual(draws, 20, $"light {light}");
            }
        }

        [Test]
        public void Models_AreMadeOnce_AndLetGo()
        {
            LightShowModel tree = LightShowArt.Model(LightShowKind.GiantTree, 0, false);
            Assert.AreSame(tree, LightShowArt.Model(LightShowKind.GiantTree, 3, false));
            LightShowArt.Forget();
            Assert.AreEqual(0, LightShowArt.Kept);
            LightShowModel again = LightShowArt.Model(LightShowKind.GiantTree, 0, false);
            Assert.AreNotSame(tree, again);
            CollectionAssert.AreEqual(tree.Vertices, again.Vertices, "the same tree");
            Assert.AreEqual(1, LightShowArt.Kept);
        }

        [Test]
        public void AThingOnTheHill_LeansWithIt_ButAHouseStandsLevel()
        {
            float Hill(float x, float z) => 3f - 0.16f * z;
            foreach (LightShowKind kind in new[] { LightShowKind.Train, LightShowKind.Workshop })
            {
                ArtModel art = LightShowArt.NewArt("Chunk");
                var lamps = new List<ShowLamp>();
                LightShowModel model = LightShowArt.Model(kind, 0, false);
                var item = new LightShowItem { Kind = kind, X = 1010, Z = 5020, Yaw = 0.5, Size = 1.1f, Turn = 3 };
                LightShowArt.Append(art.Parts[0], lamps, model, item, 1000, 5000, Hill);
                Assert.AreEqual(model.Triangles, art.TriangleCount);
                Assert.AreEqual(model.Lamps.Length, lamps.Count);
                Assert.AreEqual(art.Parts[0].Vertices.Count, art.Parts[0].Uvs.Count);

                double sin = Math.Sin(item.Yaw), cos = Math.Cos(item.Yaw);
                for (int i = 0; i < model.Vertices.Length; i += 37)
                {
                    Vec3 v = model.Vertices[i], w = art.Parts[0].Vertices[i];
                    Assert.AreEqual(10 + 1.1 * (cos * v.X + sin * v.Z), w.X, 1e-3);
                    Assert.AreEqual(20 + 1.1 * (cos * v.Z - sin * v.X), w.Z, 1e-3);
                    float foot = kind == LightShowKind.Train ? Hill(w.X, w.Z) : Hill(10f, 20f);
                    Assert.AreEqual(foot + 1.1f * v.Y, w.Y, 1e-3, kind.ToString());
                }
                foreach (ShowLamp lamp in lamps.Where(l => l.OnSnow)) Assert.AreEqual(Hill(lamp.At.X, lamp.At.Z), lamp.At.Y, 1e-3, "a pool lies on the snow");
            }
        }

        #region The lights

        [Test]
        public void EveryCell_HasItsColour_AndItsTurn()
        {
            foreach (ShowLight light in (ShowLight[])Enum.GetValues(typeof(ShowLight)))
            {
                for (int turn = 0; turn < LightShowPalette.Turns; turn++)
                {
                    int cell = LightShowPalette.Cell(light, turn);
                    Assert.IsTrue(LightShowPalette.IsLight(cell));
                    Assert.AreEqual(light, LightShowPalette.LightOf(cell));
                    Assert.AreEqual(turn, LightShowPalette.TurnOf(cell));
                    int later = LightShowPalette.Later(cell, 5);
                    Assert.AreEqual(light, LightShowPalette.LightOf(later), "another turn, never another colour");
                    Assert.AreEqual(turn < LightShowPalette.Chase ? (turn + 5) % LightShowPalette.Chase : turn, LightShowPalette.TurnOf(later));
                    ArtColor day = LightShowPalette.Color(cell);
                    Assert.Greater(Math.Max(day.R, Math.Max(day.G, day.B)), 0.6f, "by day a bulb has its colour");
                }
            }
            foreach (ShowPaint paint in (ShowPaint[])Enum.GetValues(typeof(ShowPaint)))
            {
                int cell = LightShowPalette.Cell(paint);
                Assert.IsFalse(LightShowPalette.IsLight(cell), paint.ToString());
                Assert.AreEqual(cell, LightShowPalette.Later(cell, 3), "paint does not chase");
            }
        }

        [Test]
        public void TheLights_RunRound_AndNeverJump()
        {
            // One turn after another has its moment, in their order, and the round closes. A bulb is at its brightest an eighth of a round after it began to light
            for (int turn = 0; turn < LightShowPalette.Chase; turn++)
            {
                double at = LightShowPalette.ChaseRound * (turn + 1) / LightShowPalette.Chase;
                int brightest = Enumerable.Range(0, LightShowPalette.Chase).OrderByDescending(t => LightShowPalette.Level(t, at)).First();
                Assert.AreEqual(turn, brightest);
                Assert.AreEqual(LightShowPalette.Level(turn, 0.4), LightShowPalette.Level(turn, 0.4 + 5 * LightShowPalette.ChaseRound), 1e-3);
            }
            for (int turn = 0; turn < LightShowPalette.Turns; turn++)
            {
                for (double t = 0; t < 60; t += 0.05)
                {
                    float level = LightShowPalette.Level(turn, t);
                    Assert.That(level, Is.InRange(0.1f, 1.001f), $"turn {turn} at {t}: nothing goes quite dark");
                }
            }
            Assert.AreEqual(LightShowPalette.Level(LightShowPalette.Steady, 1), LightShowPalette.Level(LightShowPalette.Steady, 7.3));

            // Safe to look at: a wink takes its time, three a second at the very most
            foreach (int turn in new[] { LightShowPalette.BlinkA, LightShowPalette.BlinkB })
            {
                int changes = 0;
                bool on = LightShowPalette.Level(turn, 0) > 0.7f;
                for (double t = 0; t < 20; t += 0.01)
                {
                    bool now = LightShowPalette.Level(turn, t) > 0.7f;
                    if (now != on) changes++;
                    on = now;
                }
                Assert.That(changes, Is.InRange(10, 2 * 3 * 20));
            }
        }

        [Test]
        public void ThePicture_IsWrittenOverAndOver_WithoutARubbishByte()
        {
            var picture = new byte[LightShowPalette.Cells * 4];
            var before = new byte[picture.Length];
            LightShowPalette.WriteLights(1.0, before);
            LightShowPalette.WriteLights(1.3, picture);
            Assert.IsFalse(picture.SequenceEqual(before), "something moved");
            LightShowPalette.WriteLights(1.0, picture);
            CollectionAssert.AreEqual(before, picture, "the same moment, the same picture");
            for (int cell = 0; cell < LightShowPalette.Cells; cell++) Assert.AreEqual(255, picture[cell * 4 + 3]);
            GC.Collect();
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++) LightShowPalette.WriteLights(i * 0.05, picture);
            Assert.Less(GC.GetAllocatedBytesForCurrentThread() - start, 200, "nothing is thrown away twenty times a second");
        }

        [Test]
        public void TheGiantTree_IsSeenFromFarUpTheHill_UntilItsOwnLampsAreThere()
        {
            Assert.AreEqual(0f, LightShowGlow.Far(LightShowGlow.FarGone), 1e-5f);
            Assert.AreEqual(0f, LightShowGlow.Far(LightShowGlow.FarReach), 1e-5f);
            for (float away = LightShowGlow.FarFull; away < LightShowGlow.FarReach - 150f; away += 10f) Assert.AreEqual(1f, LightShowGlow.Far(away), 1e-5f);
            // They take over before the tree's own begin to go
            Assert.LessOrEqual(LightShowGlow.FarFull, 0.66f * LightShowGlow.MostReach + 0.1f);

            var eye = new SoftEye { Position = new Vec3(3f, 2f, 1f), Right = new Vec3(1f, 0f, 0f), Up = new Vec3(0f, 1f, 0f), Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.6f, Aspect = 1.8f };
            foreach (float z in new[] { 101f, 701f })
            {
                var foot = new Vec3(20f, -0.16f * z, z);
                float away = (foot - eye.Position).Length;
                for (int i = 0; i <= LightShowGlow.FarLamps; i++)
                {
                    ShowLamp lamp = LightShowGlow.FarLamp(i, foot, eye, away);
                    Assert.IsTrue(LightShowPalette.IsLight(lamp.Cell));
                    Vec3 to = lamp.At - eye.Position;
                    Assert.Less(to.Length, LightShowGlow.FarDrawn + 10f, "near enough for the fog to let it through");

                    // As the eye sees it, it is on the tree
                    float further = Math.Max(1f, away / LightShowGlow.FarDrawn);
                    Vec3 there = eye.Position + to * further;
                    Assert.Less(Math.Abs(there.X - foot.X), LightShowArt.TreeReach + 0.1f);
                    Assert.That(there.Y - foot.Y, Is.InRange(1f, LightShowArt.TreeHigh));
                    if (i == 0) Assert.AreEqual(LightShowArt.StarAt, there.Y - foot.Y, 0.05f, "the star at its top");
                    Assert.GreaterOrEqual(lamp.Size / to.Length, 0.9f * LightShowGlow.FarSize, "never too small to see");
                }
            }
        }

        [Test]
        public void MoreLampsThanThereIsRoomFor_LoseTheirReach_AndGetItBack()
        {
            // As many lamps as the reach lets in: it settles under the most, and comes back when there are fewer
            const int most = 900;
            float reach = 1f;
            for (int frame = 0; frame < 600; frame++) reach = LightShowGlow.NextReach(reach, Math.Min(most, (int)(1500 * reach)), most);
            Assert.That(1500 * reach, Is.InRange(0.8f * most, 0.95f * most));
            for (int frame = 0; frame < 600; frame++) reach = LightShowGlow.NextReach(reach, (int)(300 * reach), most);
            Assert.AreEqual(1f, reach);
            for (int frame = 0; frame < 600; frame++) reach = LightShowGlow.NextReach(reach, most, most);
            Assert.AreEqual(0.2f, reach, 1e-3f, "never blind");
        }

        [Test]
        public void AGlow_FadesWithTheWayThere_AndWithTheDay()
        {
            var lamp = new ShowLamp { At = new Vec3(0f, 5f, 40f), Size = 2f, Cell = (byte)LightShowPalette.Cell(ShowLight.Red, 0) };
            var pool = lamp;
            pool.OnSnow = true;
            Assert.Greater(LightShowGlow.Reach(lamp), 60f);
            Assert.LessOrEqual(LightShowGlow.Reach(pool), LightShowGlow.PoolReach, "a pool is only seen from near");
            Assert.AreEqual(1f, LightShowGlow.Fade(0.3f), 1e-3f);
            Assert.AreEqual(0f, LightShowGlow.Fade(1f), 1e-3f);
            Assert.Greater(LightShowGlow.Night(1f), 2f * LightShowGlow.Night(0.25f));

            // Never more than its share of the mesh, whatever the lamp
            var mesh = new SoftMesh(LightShowGlow.Lamps * LightShowGlow.Vertices, LightShowGlow.Lamps * LightShowGlow.Indices);
            Assert.LessOrEqual(mesh.Vertices.Length, 65535, "sixteen bits an index");
            var eye = new SoftEye { Position = new Vec3(0f, 2f, 0f), Right = new Vec3(1f, 0f, 0f), Up = new Vec3(0f, 1f, 0f), Forward = new Vec3(0f, 0f, 1f), TanHalfFov = 0.6f, Aspect = 1.8f };
            foreach (ShowLamp one in new[] { lamp, pool, new ShowLamp { At = new Vec3(0f, 5f, 40f), Size = 9f, Cell = lamp.Cell } })
            {
                mesh.Clear();
                LightShowGlow.Draw(mesh, eye, one, 1f, 1f, 1f);
                Assert.That(mesh.VertexCount, Is.InRange(4, LightShowGlow.Vertices));
            }
            mesh.Clear();
            LightShowGlow.Draw(mesh, eye, lamp, 1f, 1f, 0f);
            Assert.AreEqual(0, mesh.VertexCount, "nothing to see is nothing to draw");
        }

        #endregion
    }
}
