using System;
using System.IO;
using System.Runtime.InteropServices;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Rendering;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The falling snow's sums, flake by flake as the shader does them: every part of every screen is as
    /// full as the rest at any speed, no flake is seen to come or go, and a flake stays where it is in
    /// the air however the eye and the world move.
    /// </summary>
    [TestFixture]
    public class SnowfallRulesTests
    {
        private const float Dt = 1f / 60f;

        private struct View
        {
            public Vec3 Right, Up, Forward;
            public float Tan, Aspect;

            public View(float aspect, float kmh, float yaw, float pitch)
            {
                float a = yaw * MathF.PI / 180f, p = pitch * MathF.PI / 180f;
                Forward = new Vec3(MathF.Sin(a) * MathF.Cos(p), -MathF.Sin(p), MathF.Cos(a) * MathF.Cos(p));
                Up = new Vec3(MathF.Sin(a) * MathF.Sin(p), MathF.Cos(p), MathF.Cos(a) * MathF.Sin(p));
                Right = new Vec3(MathF.Cos(a), 0f, -MathF.Sin(a));
                Aspect = aspect;
                Tan = MathF.Tan(ViewFov.Apply(SpeedFov.Target(75f, 100f, 0.2f, kmh), aspect, 75f) * MathF.PI / 360f);
            }

            /// <summary>Where in the picture a place is, -1 to 1 each way, and how deep.</summary>
            public float Depth(Vec3 at, out float x, out float y)
            {
                float depth = Dot(at, Forward);
                x = Dot(at, Right) / (depth * Tan * Aspect);
                y = Dot(at, Up) / (depth * Tan);
                return depth;
            }
        }

        private static float Dot(Vec3 a, Vec3 b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

        // Where a flake is from the eye, sway aside
        private static Vec3 Place(SnowfallAir air, int kind, Vec3 seed, Vec3 phase, Vec3 offset)
        {
            return new Vec3(
                offset.X + SnowfallRules.Wrap(seed.X, phase.X, air.Side(kind)),
                offset.Y + SnowfallRules.Wrap(seed.Y, phase.Y, air.Height(kind)),
                offset.Z + SnowfallRules.Wrap(seed.Z, phase.Z, air.Side(kind)));
        }

        [TestCase(9f / 19.5f)]
        [TestCase(3f / 4f)]
        [TestCase(4f / 3f)]
        [TestCase(16f / 9f)]
        [TestCase(21f / 9f)]
        [TestCase(32f / 9f)]
        public void EveryPartOfTheScreen_IsAsFullAsTheRest(float aspect)
        {
            const int Flakes = 100000;
            foreach (float kmh in new[] { 0f, 120f, 180f })
            {
                foreach (float yaw in new[] { 0f, 45f, 90f })
                {
                    foreach (float pitch in new[] { -20f, 5f, 35f })
                    {
                        var view = new View(aspect, kmh, yaw, pitch);
                        for (int kind = 0; kind < SnowfallRules.Kinds; kind++)
                        {
                            var air = new SnowfallAir();
                            air.Shape(aspect);
                            double z = 0.0;
                            for (int i = 0; i < 40; i++) air.Step(Dt, 0.0, 0.0, z += kmh / 3.6 * Dt, 5f, 0.5f);
                            Vec3 offset = air.Offset(kind, view.Forward), phase = air.Phase(kind, 0.0, 0.0, z, offset);
                            float deepest = SnowfallRules.Of((SnowKind)kind).Depth;

                            var across = new float[10];
                            var up = new float[10];
                            float all = 0f;
                            var random = new ArtRandom(77 + kind);
                            for (int i = 0; i < Flakes; i++)
                            {
                                Vec3 at = Place(air, kind, new Vec3(random.Next(), random.Next(), random.Next()), phase, offset);
                                float depth = view.Depth(at, out float x, out float y);
                                float seen = depth > 0f ? SnowfallRules.Fade(depth, deepest) : 0f;
                                if (seen <= 0f || MathF.Abs(x) >= 1f || MathF.Abs(y) >= 1f) continue;
                                across[(int)((x + 1f) * 5f)] += seen;
                                up[(int)((y + 1f) * 5f)] += seen;
                                all += seen;
                            }
                            for (int i = 0; i < 10; i++)
                            {
                                string where = $"{(SnowKind)kind} at {kmh} km/h, yaw {yaw}, pitch {pitch}, tenth {i}";
                                Assert.That(across[i] / all, Is.InRange(0.08f, 0.12f), "across: " + where);
                                Assert.That(up[i] / all, Is.InRange(0.08f, 0.12f), "up: " + where);
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void NoFlakeInSight_IsNearTheBoxesEdge()
        {
            // A flake that crosses an edge jumps to the other one, so it must be out of sight there. In sight
            // is anywhere in the picture, and a little round it for a flake's own size and sway
            foreach (float aspect in new[] { 0.3f, 0.46f, 0.75f, 0.99f, 1.2f, 1.34f, 1.78f, 2.34f, 3.56f, 5f })
            {
                foreach (float kmh in new[] { 0f, 180f })
                {
                    for (float yaw = 0f; yaw < 360f; yaw += 15f)
                    {
                        foreach (float pitch in new[] { -40f, 0f, 20f, 40f })
                        {
                            var view = new View(aspect, kmh, yaw, pitch);
                            const float Deepest = 10f;
                            SnowfallRules.Box(aspect, Deepest, out float side, out float height, out float ahead);
                            foreach (float depth in new[] { 0.65f, 1.5f, 5f, 9.7f })
                            {
                                Assert.Greater(SnowfallRules.Fade(depth, Deepest), 0.01f);
                                for (int corner = 0; corner < 4; corner++)
                                {
                                    float x = (corner % 2 * 2 - 1) * depth * view.Tan * aspect, y = (corner / 2 * 2 - 1) * depth * view.Tan;
                                    Vec3 at = view.Forward * (depth - ahead) + view.Right * x + view.Up * y;
                                    string where = $"aspect {aspect}, yaw {yaw}, pitch {pitch}, {depth} m deep";
                                    Assert.Less(MathF.Abs(at.X), 0.5f * side, where);
                                    Assert.Less(MathF.Abs(at.Z), 0.5f * side, where);
                                    Assert.Less(MathF.Abs(at.Y), 0.5f * height, where);
                                }
                            }
                        }
                    }
                }
            }
        }

        [Test]
        public void AFlake_StaysWhereItIsInTheAir_HoweverTheEyeMoves()
        {
            const float Aspect = 16f / 9f;
            var random = new ArtRandom(5);
            for (int kind = 0; kind < SnowfallRules.Kinds; kind++)
            {
                var air = new SnowfallAir();
                air.Shape(Aspect);

                // 60 km down a run and 9 km below its start
                double x = 12.0, y = -9000.0, z = 60000.0;
                for (int i = 0; i < 100; i++) air.Step(Dt, x, y, z += 0.4, 3f, 0f);
                var view = new View(Aspect, 90f, 0f, 5f);
                Vec3 before = air.Offset(kind, view.Forward), phase = air.Phase(kind, x, y, z, before);

                // The eye goes a metre on and looks round; no time passes
                var turned = new View(Aspect, 90f, 25f, -5f);
                air.Step(0f, x + 0.3, y - 0.2, z + 1.0, 3f, 0f);
                Vec3 after = air.Offset(kind, turned.Forward), next = air.Phase(kind, x + 0.3, y - 0.2, z + 1.0, after);

                int same = 0;
                for (int i = 0; i < 5000; i++)
                {
                    var seed = new Vec3(random.Next(), random.Next(), random.Next());
                    Vec3 was = Place(air, kind, seed, phase, before), now = Place(air, kind, seed, next, after);
                    double dx = now.X + 0.3 - was.X, dy = now.Y - 0.2 - was.Y, dz = now.Z + 1.0 - was.Z;

                    // The same place, or the same place in the next box over
                    Assert.Less(Math.Abs(dx - air.Side(kind) * Math.Round(dx / air.Side(kind))), 0.001, "x");
                    Assert.Less(Math.Abs(dy - air.Height(kind) * Math.Round(dy / air.Height(kind))), 0.001, "y");
                    Assert.Less(Math.Abs(dz - air.Side(kind) * Math.Round(dz / air.Side(kind))), 0.001, "z");
                    if (Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz) < 0.003) same++;
                }
                Assert.Greater(same, 2000, "most are still in the same box");
            }
        }

        [Test]
        public void Snow_FallsAndIsBlown_AsItsKindDoes()
        {
            for (int kind = 0; kind < SnowfallRules.Kinds; kind++)
            {
                SnowfallRules.Kind of = SnowfallRules.Of((SnowKind)kind);
                var air = new SnowfallAir();
                air.Shape(1.6f);
                air.Step(0f, 0.0, 0.0, 0.0, 0f, 0f);
                Vec3 from = air.Phase(kind, 0.0, 0.0, 0.0, Vec3.Zero);
                for (int i = 0; i < 30; i++) air.Step(Dt, 0.0, 0.0, 0.0, 2f, 0f);
                Vec3 to = air.Phase(kind, 0.0, 0.0, 0.0, Vec3.Zero);

                float right = (to.X - from.X) * air.Side(kind), down = (from.Y - to.Y) * air.Height(kind);
                if (down < 0f) down += air.Height(kind);
                Assert.AreEqual(1f, right, 0.001f, "half a second of a wind of 2 m/s");
                Assert.AreEqual(0.5f * of.Fall, down, 0.001f);
                Assert.AreEqual(-of.Fall, air.Past(kind).Y, 1e-4f);

                // Riding through it: the grains stand still in the air, the light ones are drawn along a little
                double z = 0.0;
                for (int i = 0; i < 5; i++) air.Step(Dt, 0.0, 0.0, z += 30.0 * Dt, 0f, 1f);
                Assert.AreEqual(-30f * (1f - of.Drag), air.Past(kind).Z, 0.01f);
                Assert.AreEqual(-of.StormFall, air.Past(kind).Y, 1e-3f);
            }
        }

        [Test]
        public void BeingPutDownSomewhereElse_IsNoJourney()
        {
            var air = new SnowfallAir();
            air.Shape(1.6f);
            air.Step(Dt, 0.0, 0.0, 0.0, 0f, 0f);
            Assert.AreEqual(Vec3.Zero, air.EyeVelocity);
            air.Step(Dt, 0.0, 0.0, 0.5, 0f, 0f);
            Assert.AreEqual(30f, air.EyeVelocity.Z, 0.01f);
            air.Step(0f, 0.0, 0.0, 0.5, 0f, 0f);
            Assert.AreEqual(30f, air.EyeVelocity.Z, 0.01f, "a pause leaves the streaks as they were");
            air.Step(Dt, 0.0, 0.0, 400.0, 0f, 0f);
            Assert.AreEqual(Vec3.Zero, air.EyeVelocity, "faster than anything rides");
            air.Cut();
            air.Step(Dt, 0.0, 0.0, 399.5, 0f, 0f);
            Assert.AreEqual(Vec3.Zero, air.EyeVelocity, "told so");
        }

        [Test]
        public void Phase_IsAlwaysInTheBox()
        {
            foreach (double drift in new[] { 0.0, 1e-12, -1e-12, 7.0, -7.0, 1e7, -1e7, 24.999999999 })
            {
                float phase = SnowfallRules.Phase(drift, 0.0, 25.0);
                Assert.That(phase, Is.InRange(0f, 0.9999999f));
                Assert.That(SnowfallRules.Wrap(0.999f, phase, 25f), Is.InRange(-12.5f, 12.5f));
            }
        }

        [Test]
        public void Flakes_FadeInTheDistance_AndInFrontOfTheLens()
        {
            Assert.AreEqual(0f, SnowfallRules.Fade(0.5f, 12f));
            Assert.AreEqual(0f, SnowfallRules.Fade(-3f, 12f), "behind the eye");
            Assert.AreEqual(1f, SnowfallRules.Fade(2f, 12f));
            Assert.AreEqual(1f, SnowfallRules.Fade(7.7f, 12f));
            Assert.AreEqual(0f, SnowfallRules.Fade(12f, 12f));

            float last = 1f;
            for (float depth = 7f; depth < 13f; depth += 0.05f)
            {
                float seen = SnowfallRules.Fade(depth, 12f);
                Assert.LessOrEqual(seen, last);
                Assert.Less(last - seen, 0.03f);
                last = seen;
            }
        }

        [Test]
        public void AShare_IsThatMuchOfTheFlakes()
        {
            Assert.AreEqual(0f, SnowfallRules.Shown(0f, 0f));
            Assert.AreEqual(1f, SnowfallRules.Shown(1f, 1f), 1e-4f);
            foreach (float share in new[] { 0.13f, 0.38f, 0.6f, 1f })
            {
                float seen = 0f;
                for (int rank = 0; rank < 256; rank++) seen += SnowfallRules.Shown(share, rank / 255f) / 256f;
                Assert.AreEqual(share, seen, 0.03f);
            }
        }

        [Test]
        public void Flakes_AreNeverUnderAPixelAndAHalf_NorFillTheScreen()
        {
            for (int kind = 0; kind < SnowfallRules.Kinds; kind++)
            {
                SnowfallRules.Kind of = SnowfallRules.Of((SnowKind)kind);
                foreach (float pixels in new[] { 480f, 1080f, 2160f })
                {
                    foreach (float depth in new[] { 0.7f, 1.5f, 4f, of.Depth })
                    {
                        foreach (float size in new[] { of.MinSize, of.MaxSize })
                        {
                            float drawn = SnowfallRules.Drawn(size, depth, 0.8f, pixels, of.Cap, out float strength);
                            float share = drawn / (2f * depth * 0.8f);
                            Assert.GreaterOrEqual(share * pixels, SnowfallRules.LeastPixels - 1e-3f);
                            Assert.LessOrEqual(share, of.Cap + 1e-5f);
                            Assert.That(strength, Is.InRange(0.05f, 1f));
                        }
                    }
                }
            }
        }

        [Test]
        public void TheThreeKinds_CanBeToldApart()
        {
            SnowfallRules.Kind clump = SnowfallRules.Of(SnowKind.Clump), star = SnowfallRules.Of(SnowKind.Classic), pellet = SnowfallRules.Of(SnowKind.Pellet);
            Assert.AreEqual(1f, clump.Share + star.Share + pellet.Share, 1e-5f);
            Assert.Less(pellet.MaxSize, star.MinSize, "small, medium, large");
            Assert.Less(star.MinSize + star.MaxSize, clump.MinSize + clump.MaxSize);
            Assert.Less(clump.Alpha, 0.5f, "a clump is see-through");
            Assert.Greater(star.Alpha, 0.85f);
            Assert.Greater(pellet.Fall, 1.5f * clump.Fall);
            Assert.AreEqual(1f, star.Stretch, "a star is never drawn out");

            // Whole turns and sways in a round of the clock, or everything would jump as it starts over
            Assert.AreEqual(0.25f, clump.Sways / SnowfallRules.ClockSeconds, 1e-4f);
            Assert.AreEqual(36f, SnowfallRules.MostTurns * 360f / SnowfallRules.ClockSeconds, 1e-4f);
        }

        [Test]
        public void Quads_SuitTheScreen()
        {
            Assert.AreEqual(20000, SnowfallRules.Quads(16f / 9f, false));
            Assert.AreEqual(9000, SnowfallRules.Quads(16f / 9f, true));
            Assert.AreEqual(SnowfallRules.LeastQuads, SnowfallRules.Quads(0.46f, true));
            Assert.AreEqual(SnowfallRules.MostQuads, SnowfallRules.Quads(32f / 9f, false));
            foreach (float odd in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
                Assert.AreEqual(20000, SnowfallRules.Quads(odd, false), "no screen yet");
            for (float aspect = 0.1f; aspect < 9f; aspect += 0.07f)
            {
                Assert.That(SnowfallRules.Quads(aspect, false), Is.InRange(SnowfallRules.LeastQuads, SnowfallRules.MostQuads));
                SnowfallRules.Box(aspect, 15f, out float side, out float height, out float ahead);
                Assert.That(side, Is.InRange(10f, 200f));
                Assert.That(height, Is.InRange(10f, 100f));
                Assert.Greater(ahead, 0f);
            }

            Assert.IsFalse(SnowfallRules.NeedsAnother(1.78f, 1.80f));
            Assert.IsTrue(SnowfallRules.NeedsAnother(1.78f, 0.46f), "a phone turned");
            Assert.IsFalse(SnowfallRules.NeedsAnother(9f, 12f), "past the widest there is, all are one");
        }

        [Test]
        public void TheMesh_HasEveryKind_WithItsOwnPictures()
        {
            Assert.AreEqual(SnowfallVertex.Stride, Marshal.SizeOf<SnowfallVertex>());
            const int Quads = 9000;
            SnowfallVertex[] vertices = SnowfallRules.Build(Quads);
            Assert.AreEqual(Quads * 4, vertices.Length);

            var count = new int[SnowfallRules.Kinds];
            var cells = new int[16];
            int alike = 0;
            for (int i = 0; i < Quads; i++)
            {
                SnowfallVertex a = vertices[i * 4];
                count[a.Kind]++;
                cells[a.Cell]++;
                int first = FlakeAtlas.First((SnowKind)a.Kind);
                Assert.That(a.Cell, Is.InRange(first, first + FlakeAtlas.Count((SnowKind)a.Kind) - 1));
                Assert.That(a.X, Is.InRange(0f, 0.99999994f));
                if (a.Size == a.Phase && a.Phase == a.Turn && a.Turn == a.Rank) alike++;

                int corners = 0;
                for (int c = 0; c < 4; c++)
                {
                    SnowfallVertex v = vertices[i * 4 + c];
                    corners |= 1 << ((v.CornerX > 0 ? 1 : 0) + (v.CornerY > 0 ? 2 : 0));
                    v.CornerX = a.CornerX;
                    v.CornerY = a.CornerY;
                    Assert.AreEqual(a, v, "a flake's corners differ in nothing else");
                }
                Assert.AreEqual(15, corners);
            }
            Assert.Less(alike, 5, "four dice, not one");
            for (int kind = 0; kind < SnowfallRules.Kinds; kind++)
            {
                Assert.AreEqual(SnowfallRules.Of((SnowKind)kind).Share, count[kind] / (float)Quads, 0.001f);
                for (int c = 0; c < FlakeAtlas.Count((SnowKind)kind); c++) Assert.Greater(cells[FlakeAtlas.First((SnowKind)kind) + c], 50);
            }

            int[] triangles = SnowfallRules.Triangles(3);
            Assert.AreEqual(18, triangles.Length);
            Assert.AreEqual(10, triangles[17]);
            for (int i = 0; i < 18; i++) Assert.AreEqual(i / 6, triangles[i] / 4);
        }

        [Test]
        public void TheShader_DoesTheSameSums()
        {
            // The numbers written out in the shader are the ones here
            string source = File.ReadAllText(ShaderPath());
            void Has(string sum) => StringAssert.Contains(sum, source);
            Has("offset.xyz + (frac(input.seed + phase.xyz) - 0.5) * box.xyz");
            Assert.AreEqual(0.65f, SnowfallRules.FadeFrom);
            Has("1.0 - smoothstep(0.65 * looks.x, looks.x, depth)");
            Assert.AreEqual(0.6f, SnowfallRules.NearClear);
            Assert.AreEqual(0.9f, SnowfallRules.NearFull - SnowfallRules.NearClear, 1e-6f);
            Has("saturate((depth - 0.6) / 0.9)");
            Assert.AreEqual(0.05f, SnowfallRules.RankBand);
            Has("saturate((show.x * 1.05 - input.dice.w) / 0.05)");
            Assert.AreEqual(1.6f, SnowfallRules.LeastPixels);
            Has("1.6 / _ScaledScreenParams.y * tall");
            Assert.AreEqual(4, SnowfallRules.MostTurns);
            Has("floor(input.dice.z * 8.99) - 4.0");
            Assert.AreEqual(4, FlakeAtlas.CellsAcross);
            Has("fmod(cell, 4.0), floor(cell / 4.0)");
            Assert.AreEqual(0.4375f, 0.5f - FlakeAtlas.Gutter / (float)FlakeAtlas.CellSize);
            Has("(place + 0.5 + side * 0.4375) / 4.0");
            StringAssert.DoesNotContain("_WorldSpaceCameraPos", source);
        }

        // From wherever the tests run: the project in Unity, the test runner's own folder outside it
        private static string ShaderPath()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                for (var folder = new DirectoryInfo(start); folder != null; folder = folder.Parent)
                {
                    string path = Path.Combine(folder.FullName, "Assets", "Shaders", "Snowfall.shader");
                    if (File.Exists(path)) return path;
                }
            }
            Assert.Fail("Snowfall.shader was not found");
            return null;
        }
    }
}
