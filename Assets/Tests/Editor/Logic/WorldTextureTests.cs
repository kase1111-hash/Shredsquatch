using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The patterns on the world's wood, bark, rock, brick, shingles and concrete: quiet enough, laid the
    /// way the thing is built (boards along a post, bark up a trunk, level rows on a roof), and on the
    /// paints that should wear them and no others.
    /// </summary>
    [TestFixture]
    public class WorldTextureTests
    {
        private const float Board = 0.25f;      // of the wood's tile

        private static ArtModel Solid(ArtTexture kind, Action<ModelBuilder> draw)
        {
            var b = new ModelBuilder("Solid");
            b.Paint("part", new ArtColor(0.5f, 0.4f, 0.3f)).Texture(kind);
            draw(b);
            return b.Build();
        }

        // ---- The tiles ---------------------------------------------------------------------------

        [TestCase(ArtTexture.Rock, 0.85f)]
        [TestCase(ArtTexture.Shingle, 0.85f)]
        [TestCase(ArtTexture.Asphalt, 0.85f)]
        [TestCase(ArtTexture.Brick, 0.78f)]
        [TestCase(ArtTexture.Wood, 0.78f)]
        [TestCase(ArtTexture.Bark, 0.78f)]
        public void Shades_StayAboveTheKindsFloor(ArtTexture kind, float floor)
        {
            foreach (byte shade in ArtTextureArt.Build(kind)) Assert.GreaterOrEqual(shade, floor * 255f - 0.51f);
        }

        [TestCase(ArtTexture.Wood)]
        [TestCase(ArtTexture.Bark)]
        [TestCase(ArtTexture.Rock)]
        [TestCase(ArtTexture.Brick)]
        [TestCase(ArtTexture.Shingle)]
        [TestCase(ArtTexture.Asphalt)]
        public void PlainSpot_IsAsBrightAsTheTile(ArtTexture kind)
        {
            Vec2 spot = ArtTextureArt.PlainSpot(kind);
            byte[] shades = ArtTextureArt.Build(kind);
            int x = (int)MathF.Round(spot.X * ArtTextureArt.Size), y = (int)MathF.Round(spot.Y * ArtTextureArt.Size);
            for (int dy = -1; dy <= 0; dy++)
            {
                for (int dx = -1; dx <= 0; dx++)
                {
                    double s = shades[(y + dy) * ArtTextureArt.Size + x + dx] / 255.0;
                    Assert.AreEqual(ArtTextureArt.LinearMean(kind), Math.Pow((s + 0.055) / 1.055, 2.4), 0.03);
                }
            }
        }

        // ---- How they lie ------------------------------------------------------------------------

        [TestCase(0.16f, 2.4f, 0.16f)]
        [TestCase(3f, 0.2f, 0.1f)]
        [TestCase(0.12f, 0.3f, 4f)]
        public void NarrowPlank_IsOneBoardAlongItsLength(float width, float height, float depth)
        {
            ArtPart part = Solid(ArtTexture.Wood, b => b.Push().Translate(2.3f, 1.1f, -0.7f).RotateY(35f).Box(width, height, depth).Pop()).Parts[0];
            float length = MathF.Max(width, MathF.Max(height, depth));
            float least = float.MaxValue, most = float.MinValue, from = float.MaxValue, to = float.MinValue;
            foreach (Vec2 uv in part.Uvs)
            {
                least = MathF.Min(least, uv.Y);
                most = MathF.Max(most, uv.Y);
                from = MathF.Min(from, uv.X);
                to = MathF.Max(to, uv.X);
            }
            Assert.AreEqual(length / ArtTextureArt.Metres(ArtTexture.Wood), to - from, 1e-3f, "the grain runs its length");
            Assert.AreEqual(MathF.Floor(least / Board), MathF.Floor(most / Board), "no joint down its middle");
        }

        [Test]
        public void WideWall_KeepsTheBoardsTrueSize()
        {
            ArtPart part = Solid(ArtTexture.Wood, b => b.Box(6f, 3f, 0.3f)).Parts[0];
            for (int i = 0; i < part.Uvs.Count; i += 3)
            {
                if (MathF.Abs(part.Normals[i].Z) < 0.5f) continue;
                for (int k = 0; k < 3; k++)
                {
                    int n = i + (k + 1) % 3;
                    Assert.AreEqual(MathF.Abs(part.Vertices[n].X - part.Vertices[i + k].X), MathF.Abs(part.Uvs[n].X - part.Uvs[i + k].X), 1e-3f);
                    Assert.AreEqual(MathF.Abs(part.Vertices[n].Y - part.Vertices[i + k].Y), MathF.Abs(part.Uvs[n].Y - part.Uvs[i + k].Y), 1e-3f);
                }
            }
        }

        [Test]
        public void Trunk_HasItsBarkUpright()
        {
            ArtPart part = Solid(ArtTexture.Bark, b => b.Cone(0.3f, 0.2f, 2.5f, 8, false, false)).Parts[0];
            for (int i = 0; i < part.Uvs.Count; i++)
            {
                Assert.AreEqual(part.Vertices[i].Y / ArtTextureArt.Metres(ArtTexture.Bark), part.Uvs[i].Y - Lowest(part), 1e-3f);
            }
        }

        private static float Lowest(ArtPart part)
        {
            float v = float.MaxValue;
            foreach (Vec2 uv in part.Uvs) v = MathF.Min(v, uv.Y);
            return v;
        }

        [Test]
        public void RoundRail_HasWholeBoardsRoundIt()
        {
            ArtPart part = Solid(ArtTexture.Wood, b => b.Tube(new Vec3(0f, 1f, 0f), new Vec3(1f, 1.4f, 3f), 0.13f, 0.13f, 6, false, false)).Parts[0];
            float most = 0f;
            foreach (Vec2 uv in part.Uvs) most = MathF.Max(most, uv.Y);
            Assert.Greater(most, 0.2f);
            Assert.AreEqual(MathF.Round(most / Board), most / Board, 1e-3f);
        }

        [TestCase(ArtTexture.Wood)]
        [TestCase(ArtTexture.Bark)]
        public void LogInTwoPieces_ShowsNoSeam(ArtTexture kind)
        {
            Vec3 a = new Vec3(0f, 0.5f, 0f), m = new Vec3(1f, 0.7f, 2f), c = new Vec3(3f, 1.1f, 6f);
            ArtPart part = Solid(kind, b =>
            {
                b.Tube(a, m, 0.2f, 0.2f, 6, false, false);
                b.Tube(m, c, 0.2f, 0.2f, 6, false, false);
            }).Parts[0];
            int half = part.Uvs.Count / 2, met = 0;
            for (int i = 0; i < half; i++)
            {
                for (int k = half; k < part.Uvs.Count; k++)
                {
                    // One place, on the same side of both pieces
                    if ((part.Vertices[i] - part.Vertices[k]).Length > 1e-4f || (part.Normals[i] - part.Normals[k]).Length > 1e-3f) continue;
                    Assert.AreEqual(part.Uvs[i].X, part.Uvs[k].X, 2e-3f);
                    Assert.AreEqual(part.Uvs[i].Y, part.Uvs[k].Y, 2e-3f);
                    met++;
                }
            }
            Assert.Greater(met, 6);
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0.6f, -0.8f)]
        public void Shingles_LieInLevelRowsUpTheRoof(float x, float z)
        {
            // A slope that falls toward (x, z) at 45 degrees
            var down = new Vec3(x, -1f, z);
            var along = new Vec3(-z, 0f, x) * 4f;
            ArtPart part = Solid(ArtTexture.Shingle, b =>
            {
                b.Triangle(Vec3.Zero, along, along + down * 2f, new Vec3(x, 1f, z));
                b.Triangle(Vec3.Zero, along + down * 2f, down * 2f, new Vec3(x, 1f, z));
            }).Parts[0];
            float slope = MathF.Sqrt(2f) / ArtTextureArt.Metres(ArtTexture.Shingle);
            for (int i = 1; i < part.Uvs.Count; i++)
            {
                float rise = part.Vertices[i].Y - part.Vertices[0].Y;
                Assert.AreEqual(rise * slope, part.Uvs[i].Y - part.Uvs[0].Y, 1e-3f);
            }
        }

        [Test]
        public void Plain_ShowsNoPattern()
        {
            ArtPart part = Solid(ArtTexture.Brick, b => b.Box(1f, 1f, 1f).Plain(true).Box(2f, 2f, 2f).Plain(false).Box(3f, 3f, 3f)).Parts[0];
            Vec2 spot = ArtTextureArt.PlainSpot(ArtTexture.Brick);
            Assert.AreEqual(part.Vertices.Count, part.Uvs.Count);
            for (int i = 0; i < part.Uvs.Count; i++)
            {
                bool plain = MathF.Abs(part.Uvs[i].X - spot.X) + MathF.Abs(part.Uvs[i].Y - spot.Y) < 1e-6f;
                Assert.AreEqual(i >= 36 && i < 72, plain, "vertex " + i);
            }
        }

        // ---- What wears them ---------------------------------------------------------------------

        private static readonly ArtTexture[] World =
        {
            ArtTexture.Wood, ArtTexture.Bark, ArtTexture.Rock, ArtTexture.Brick, ArtTexture.Shingle, ArtTexture.Asphalt
        };

        private static readonly string[] Models =
        {
            "Pine", "Birch", "DeadTree", "FallenLog", "Rock", "RockLarge", "ChairliftTower", "Lodge", "LodgePlinth", "Cabin", "CabinPlinth",
            "CliffCabin", "CliffBoulder", "LogRamp", "RailFence", "LiftTerminal", "InfoSign", "Tree0", "Tree1", "Tree2", "Tree3", "Tree5", "Tree6", "TownStreet", "TownFlat"
        };

        private static ArtModel Build(string name)
        {
            switch (name)
            {
                case "Lodge": return LodgeArt.Build(0);
                case "LodgePlinth": return LodgeArt.BuildPlinth();
                case "Cabin": return CabinArt.Build(2);
                case "CabinPlinth": return CabinArt.BuildPlinth();
                case "CliffCabin": return CliffFieldArt.Cabin(0);
                case "CliffBoulder": return CliffFieldArt.Boulder(1);
                case "LogRamp": return LogRampArt.Build();
                case "RailFence": return RailFenceArt.Span();
                case "LiftTerminal": return LiftArt.Terminal(LiftKind.Gondola, 3.5f, 0);
                case "InfoSign": return PropArt.InfoSign("LODGE", 0);
                case "TownStreet": return Town(true);
                case "TownFlat": return Town(false);
            }
            if (name.StartsWith("Tree")) return ForestArt.Model((ForestLayout.Species)(name[4] - '0'), 0);
            return ArtLibrary.Build((ArtKind)Enum.Parse(typeof(ArtKind), name), 0);
        }

        private static ArtModel Town(bool solids)
        {
            var items = new List<TownItem>();
            const int cx = 1, cz = 37;
            TownLayout.ItemsInRect(42, (cx - 0.5) * 256, (cz - 0.5) * 256, (cx + 0.5) * 256, (cz + 0.5) * 256, items);
            TownArt.BuildChunk(42, items, cx * 256, cz * 256.0, (x, z) => 0f, false, out ArtModel s, out ArtModel f, out _);
            return solids ? s : f;
        }

        [TestCaseSource(nameof(Models))]
        public void Textures_AreLaidWholeAndUntorn(string name)
        {
            ArtModel model = Build(name);
            int textured = 0;
            foreach (ArtPart part in model.Parts)
            {
                Assert.That(part.Uvs.Count, Is.EqualTo(0).Or.EqualTo(part.Vertices.Count), part.Name);
                if (Array.IndexOf(World, part.Texture) < 0) continue;
                textured++;
                float metres = ArtTextureArt.Metres(part.Texture);
                for (int i = 0; i + 2 < part.Uvs.Count; i += 3)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        Vec2 a = part.Uvs[i + k], b = part.Uvs[i + (k + 1) % 3];
                        float du = b.X - a.X, dv = b.Y - a.Y;
                        float tiles = MathF.Sqrt(du * du + dv * dv) * metres;
                        float length = (part.Vertices[i + (k + 1) % 3] - part.Vertices[i + k]).Length;
                        Assert.LessOrEqual(tiles, length * 2.6f + 0.03f, part.Name + ": the pattern is squeezed (but for the tips of branches)");
                    }
                }
            }
            Assert.That(model.Parts.Count, Is.GreaterThan(0));
            if (name != "Birch") Assert.Greater(textured, 0, "something of it has a pattern");
        }

        [TestCaseSource(nameof(Models))]
        public void SnowAndNeedles_StayClean(string name)
        {
            foreach (ArtPart part in Build(name).Parts)
            {
                string paint = part.Name.ToLowerInvariant();
                if (paint.Contains("snow") || paint.Contains("needle") || paint.Contains("glass") || paint.Contains("window"))
                {
                    Assert.AreEqual(ArtTexture.None, part.Texture, part.Name);
                }
            }
        }

        [TestCase("logs", ArtTexture.Wood)]
        [TestCase("roof", ArtTexture.Shingle)]
        [TestCase("stone", ArtTexture.Brick)]
        public void Lodge_WearsWhatItIsBuiltOf(string part, ArtTexture texture)
        {
            Assert.AreEqual(texture, LodgeArt.Build(0).Parts.Find(p => p.Name == part).Texture);
        }

        // A shop front of brick, five of boards, and the same in the light look, which has every other paint
        [Test]
        public void Town_HasBrickAndPaintedBoards([Values(false, true)] bool light)
        {
            var b = new ModelBuilder("Paints");
            for (int paint = 0; paint < 6; paint++) TownArt.PaintOf(b, paint, light);
            foreach (ArtPart part in b.Build().Parts)
            {
                Assert.AreEqual(part.Name == "Paint0" ? ArtTexture.Brick : ArtTexture.Wood, part.Texture, part.Name);
            }
        }

        [Test]
        public void Cars_AreSmooth()
        {
            for (int paint = 0; paint < 6; paint++)
            {
                foreach (ArtPart part in CarArt.Build(VehicleKind.Car, 0, paint).Parts)
                {
                    if (!part.Name.StartsWith("Paint")) continue;
                    Vec2 spot = ArtTextureArt.PlainSpot(part.Texture);
                    foreach (Vec2 uv in part.Uvs)
                    {
                        Assert.AreEqual(spot.X, uv.X, 1e-6f);
                        Assert.AreEqual(spot.Y, uv.Y, 1e-6f);
                    }
                }
            }
        }

        // ---- Round things ------------------------------------------------------------------------

        [Test]
        public void RoundProps_AreShadedRound()
        {
            AssertRound(PropArt.Balloon(0, 0), PropArt.LatexPart);
            AssertRound(PropArt.SnowmanBody(0), PropArt.SnowPart);
            AssertRound(PropArt.SnowmanHead(), PropArt.SnowPart);
            AssertRound(LiftArt.Terminal(LiftKind.Gondola, 3.5f, 0), LiftArt.BeaconPart);
        }

        private static void AssertRound(ArtModel model, string name)
        {
            ArtPart part = model.Parts.Find(p => p.Name == name);
            int bent = 0;
            for (int i = 0; i + 2 < part.Normals.Count; i += 3)
            {
                if ((part.Normals[i] - part.Normals[i + 1]).Length > 0.01f) bent++;
                for (int k = 0; k < 3; k++) Assert.AreEqual(1f, part.Normals[i + k].Length, 1e-3f);
            }
            Assert.Greater(bent, 30, model.Name);
        }
    }
}
