using System;
using System.Collections.Generic;
using NUnit.Framework;
using Shredsquatch.Art;
using Shredsquatch.Npc;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The cabin, the ski lodge and the log ramp: sound geometry within their draw budgets,
    /// windows that glow in a material no other model shares, logs that lie flat on the log
    /// ramp's deck, and the cabin's solids standing only where the rider can never meet them
    /// from the drift, the roof or the landing, yet filling its gables.
    /// </summary>
    [TestFixture]
    public class StructureArtTests
    {
        // What each draws besides its model: the cabin its drift and its lip stripe, the log ramp
        // its deck and its lip stripe (a kicker body is 8 triangles, a stripe a 12-triangle cube)
        private const int CabinExtraParts = 2;
        private const int LogRampExtraParts = 2;
        private const int ExtraTriangles = 8 + 12;

        private const float Tolerance = 1e-3f;
        private static readonly float[] PlinthDepths = { CabinArt.MinPlinthDepth, 1f, 2.5f, 6f };

        private static IEnumerable<ArtModel> StructureModels()
        {
            for (int variant = 0; variant < CabinArt.Variants; variant++) yield return CabinArt.Build(variant);
            yield return CabinArt.BuildPlinth();
            for (int variant = 0; variant < LodgeArt.Variants; variant++) yield return LodgeArt.Build(variant);
            yield return LodgeArt.BuildPlinth();
            yield return LogRampArt.Build();
        }

        // Every other model the game draws through ArtMeshFactory that takes no chunk
        private static IEnumerable<ArtModel> OtherModels()
        {
            foreach (ArtKind kind in Enum.GetValues(typeof(ArtKind)))
            {
                for (int variant = 0; variant < ArtLibrary.VariantCount(kind); variant++) yield return ArtLibrary.Build(kind, variant);
            }

            for (int look = 0; look < PropArt.SnowmanLooks; look++)
            {
                yield return PropArt.Snowman(look);
                yield return PropArt.SnowmanHat(look);
            }
            for (int difficulty = 0; difficulty < PropArt.TrailDifficulties; difficulty++) yield return PropArt.TrailSign(difficulty, "CRUISER");
            yield return PropArt.WarningSign(PropLayout.DropWord);
            yield return PropArt.ChristmasTree();
            for (int colour = 0; colour < PropArt.BalloonColourCount; colour++) yield return PropArt.Balloon(colour, 0);
            yield return PropArt.BalloonStake();
            yield return PropArt.Bit();

            yield return CliffArt.BuildHazardPole();
            yield return ProjectileArt.Snowball();
            yield return ProjectileArt.SnowPuff();
            yield return ProjectileArt.DizzyStars();
            yield return SasquatchArt.Head();
            yield return SasquatchArt.Mane();
            yield return SasquatchArt.Claws(0);
            yield return SasquatchArt.Claws(1);

            foreach (ArtModel bone in BirdArt.BuildBones())
            {
                if (bone != null) yield return bone;
            }
            foreach (NpcArchetype archetype in Enum.GetValues(typeof(NpcArchetype)))
            {
                foreach (ArtModel bone in NpcArt.BuildBody(archetype))
                {
                    if (bone != null) yield return bone;
                }
            }
            foreach (CritterKind kind in Enum.GetValues(typeof(CritterKind)))
            {
                for (int variant = 0; variant < WildlifeArt.VariantCount(kind); variant++)
                {
                    foreach (ArtModel bone in WildlifeArt.BuildBody(kind, variant))
                    {
                        if (bone != null) yield return bone;
                    }
                }
            }
        }

        private static ArtPart Part(ArtModel model, string name)
        {
            foreach (ArtPart part in model.Parts)
            {
                if (part.Name == name) return part;
            }
            return null;
        }

        // The key ArtMeshFactory.GetMaterial shares a material by: two parts with the same key
        // are drawn with the same material
        private static string MaterialKey(ArtPart part)
        {
            return part.Color.R.ToString("F3") + "," + part.Color.G.ToString("F3") + "," + part.Color.B.ToString("F3")
                + "|" + part.Emission.R.ToString("F3") + "," + part.Emission.G.ToString("F3") + "," + part.Emission.B.ToString("F3")
                + "|" + part.Smoothness.ToString("F2") + "|" + part.Metallic.ToString("F2");
        }

        // Points through a box (its corners, edges, faces and inside), in the space it is given in
        private static IEnumerable<Vec3> Samples(CliffArt.RockCollider box)
        {
            const int steps = 8;
            for (int i = 0; i <= steps; i++)
            {
                for (int j = 0; j <= steps; j++)
                {
                    for (int k = 0; k <= steps; k++)
                    {
                        float u = -1f + 2f * i / steps;
                        float v = -1f + 2f * j / steps;
                        float w = -1f + 2f * k / steps;
                        yield return box.Centre + box.Right * (u * box.HalfSize.X) + box.Up * (v * box.HalfSize.Y)
                            + box.Forward * (w * box.HalfSize.Z);
                    }
                }
            }
        }

        private static bool Inside(CliffArt.RockCollider box, Vec3 p)
        {
            Vec3 d = p - box.Centre;
            return Math.Abs(Vec3.Dot(d, box.Right)) <= box.HalfSize.X
                && Math.Abs(Vec3.Dot(d, box.Up)) <= box.HalfSize.Y
                && Math.Abs(Vec3.Dot(d, box.Forward)) <= box.HalfSize.Z;
        }

        private static bool InsideAny(List<CliffArt.RockCollider> boxes, Vec3 p)
        {
            foreach (CliffArt.RockCollider box in boxes)
            {
                if (Inside(box, p)) return true;
            }
            return false;
        }

        // The boxes a rider crashes into: the walls and the plinth at a given depth
        private static List<CliffArt.RockCollider> CabinCrashSolids(float plinthDepth)
        {
            var solids = new List<CliffArt.RockCollider>();
            CabinArt.Walls(solids);
            solids.Add(CabinArt.Plinth(plinthDepth));
            return solids;
        }

        // The drift's surface over the deck and just past its edges: the deck plane, falling away
        // at the side slope beyond the deck's half width (ProceduralMeshGenerator.GenerateKicker)
        private static float DriftY(float x, float z)
        {
            double deckTan = (StructureLayout.CabinYLip - StructureLayout.CabinEntryY) / StructureLayout.CabinZLip;
            double past = Math.Max(0.0, Math.Abs(x) - StructureLayout.CabinWidth * 0.5);
            double sideTan = Math.Tan(StructureLayout.CabinSideSlope * Math.PI / 180.0);
            return (float)(StructureLayout.CabinEntryY + z * deckTan - past * sideTan);
        }

        [Test]
        public void EveryModel_IsSoundGeometry()
        {
            int models = 0;
            foreach (ArtModel model in StructureModels())
            {
                models++;
                Assert.Greater(model.TriangleCount, 0, model.Name);

                foreach (ArtPart part in model.Parts)
                {
                    string where = model.Name + "/" + part.Name;
                    Assert.Greater(part.Vertices.Count, 0, where + " is empty");
                    Assert.AreEqual(0, part.Vertices.Count % 3, where);
                    Assert.AreEqual(part.Vertices.Count, part.Normals.Count, where);

                    for (int i = 0; i < part.Vertices.Count; i += 3)
                    {
                        Vec3 a = part.Vertices[i], b = part.Vertices[i + 1], c = part.Vertices[i + 2];
                        Vec3 n = part.Normals[i];
                        Assert.IsFalse(float.IsNaN(a.X + a.Y + a.Z + b.X + b.Y + b.Z + c.X + c.Y + c.Z), where);
                        Assert.AreEqual(1f, n.Length, 0.001f, where + " normal length");

                        Vec3 face = Vec3.Cross(b - a, c - a);
                        Assert.Greater(face.Length, 0f, where + " has a degenerate triangle");
                        Assert.Greater(Vec3.Dot(face.Normalized(), n), 0.999f, where + " winding");
                    }

                    Assert.That(part.Smoothness, Is.InRange(0f, 1f), where);
                    Assert.That(part.Metallic, Is.InRange(0f, 1f), where);
                    Assert.LessOrEqual(Math.Max(part.Emission.R, Math.Max(part.Emission.G, part.Emission.B)), 1f, where + " glows too bright for WebGL");
                }
            }
            Assert.AreEqual(CabinArt.Variants + LodgeArt.Variants + 3, models);
        }

        [Test]
        public void EachStructure_StaysWithinItsDrawBudget()
        {
            ArtModel cabinPlinth = CabinArt.BuildPlinth();
            for (int variant = 0; variant < CabinArt.Variants; variant++)
            {
                ArtModel cabin = CabinArt.Build(variant);
                Assert.LessOrEqual(cabin.Parts.Count + cabinPlinth.Parts.Count + CabinExtraParts, 8, "cabin " + variant + ": each part is a draw call");
                Assert.Less(cabin.TriangleCount + cabinPlinth.TriangleCount + ExtraTriangles, 3000, "cabin " + variant);
            }

            ArtModel lodgePlinth = LodgeArt.BuildPlinth();
            for (int variant = 0; variant < LodgeArt.Variants; variant++)
            {
                ArtModel lodge = LodgeArt.Build(variant);
                Assert.LessOrEqual(lodge.Parts.Count + lodgePlinth.Parts.Count, 10, "lodge " + variant + ": each part is a draw call");
                Assert.Less(lodge.TriangleCount + lodgePlinth.TriangleCount, 6000, "lodge " + variant);
            }

            ArtModel logs = LogRampArt.Build();
            Assert.LessOrEqual(logs.Parts.Count + LogRampExtraParts, 5, "log ramp: each part is a draw call");
            Assert.Less(logs.TriangleCount + ExtraTriangles, 2500, "log ramp");
        }

        [Test]
        public void Windows_GlowInAMaterialNoOtherModelShares()
        {
            // The cabins' and the lodges' windows share one warm material, and only they wear it
            string window = null;
            foreach (ArtModel model in StructureModels())
            {
                ArtPart glass = Part(model, LodgeArt.WindowPart);
                if (glass == null) continue;

                if (window == null) window = MaterialKey(glass);
                Assert.AreEqual(window, MaterialKey(glass), model.Name + " windows share the one window material");
                Assert.IsFalse(glass.Emission.IsBlack, model.Name + " windows glow at night");
                Assert.LessOrEqual(Math.Max(glass.Emission.R, Math.Max(glass.Emission.G, glass.Emission.B)), 1f, model.Name);
            }
            Assert.IsNotNull(window, "the cabins and lodges have windows");
            Assert.AreEqual(CabinArt.WindowPart, LodgeArt.WindowPart);
            for (int variant = 0; variant < CabinArt.Variants; variant++) Assert.IsNotNull(Part(CabinArt.Build(variant), CabinArt.WindowPart), "cabin " + variant);
            for (int variant = 0; variant < LodgeArt.Variants; variant++) Assert.IsNotNull(Part(LodgeArt.Build(variant), LodgeArt.WindowPart), "lodge " + variant);

            foreach (ArtModel model in StructureModels())
            {
                foreach (ArtPart part in model.Parts)
                {
                    if (part.Name == LodgeArt.WindowPart) continue;
                    Assert.AreNotEqual(window, MaterialKey(part), model.Name + "/" + part.Name + " would glow like a window");
                }
            }

            int others = 0;
            foreach (ArtModel model in OtherModels())
            {
                others++;
                foreach (ArtPart part in model.Parts)
                {
                    Assert.AreNotEqual(window, MaterialKey(part), model.Name + "/" + part.Name + " shares the windows' material");
                }
            }
            Assert.Greater(others, 40);
        }

        [Test]
        public void Cabin_LeavesTheDriftTheRoofAndTheLandingClear()
        {
            // (a) entry to lip: nothing above the drift; (b) lip to eave: nothing above the roof
            // plane; both within the roof's half width. The ridden roof slab is held to them too.
            foreach (float depth in PlinthDepths)
            {
                List<CliffArt.RockCollider> boxes = CabinCrashSolids(depth);
                boxes.Add(CabinArt.RoofSlab());
                foreach (CliffArt.RockCollider box in boxes)
                {
                    foreach (Vec3 p in Samples(box))
                    {
                        if (Math.Abs(p.X) > CabinArt.RoofHalfWidth || p.Z < 0f) continue;
                        if (p.Z <= CabinArt.ZLip)
                        {
                            Assert.LessOrEqual(p.Y, DriftY(p.X, p.Z) + Tolerance, $"(a) above the drift at ({p.X}, {p.Y}, {p.Z})");
                        }
                        else if (p.Z <= CabinArt.EaveZ + Tolerance)
                        {
                            Assert.LessOrEqual(p.Y, CabinArt.RoofY(p.Z) + Tolerance, $"(b) above the roof at ({p.X}, {p.Y}, {p.Z})");
                        }
                    }
                }

                // (c) nothing to crash into past the eave, where the landing fan opens
                foreach (CliffArt.RockCollider box in CabinCrashSolids(depth))
                {
                    foreach (Vec3 p in Samples(box))
                    {
                        Assert.LessOrEqual(p.Z, CabinArt.EaveZ + Tolerance, $"(c) solid past the eave at ({p.X}, {p.Y}, {p.Z})");
                    }
                }
            }
        }

        [Test]
        public void Cabin_SolidsStandUnderTheRoofBetweenTheLipAndTheEave()
        {
            foreach (float depth in PlinthDepths)
            {
                foreach (CliffArt.RockCollider box in CabinCrashSolids(depth))
                {
                    foreach (Vec3 p in Samples(box))
                    {
                        string where = $" at ({p.X}, {p.Y}, {p.Z}), plinth {depth} m";
                        Assert.GreaterOrEqual(p.Z, (float)StructureLayout.CabinZLip - Tolerance, "uphill of the lip" + where);
                        Assert.LessOrEqual(p.Z, (float)(StructureLayout.CabinZLip + StructureLayout.CabinEave) + Tolerance, "past the eave" + where);
                        Assert.LessOrEqual(Math.Abs(p.X), (float)StructureLayout.CabinRoofHalfWidth + Tolerance, "wider than the roof" + where);
                        Assert.LessOrEqual(p.Y, CabinArt.RoofY(p.Z) + Tolerance, "through the roof" + where);
                    }
                }
            }
        }

        [Test]
        public void Cabin_Walls_FillEachHalfGableUpToTheRoofSlab()
        {
            // Riding into a gable from the side meets a wall from the floor up to the roof slab: all
            // the way from the lip to the plinth's end, the gap the wall's steps leave under the
            // slab is less than a third of a metre, too small to ride into
            var walls = new List<CliffArt.RockCollider>();
            CabinArt.Walls(walls);
            CliffArt.RockCollider roof = CabinArt.RoofSlab();
            const float step = 0.005f;

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (CabinArt.GableX - CabinArt.GableThickness * 0.5f);
                for (float dz = step; dz < CabinArt.PlinthLength; dz += 0.01f)
                {
                    float z = CabinArt.ZLip + dz;
                    string where = $" at x {x}, z {z}";

                    // How high the wall stands unbroken from the floor here
                    float top = CabinArt.FloorY;
                    for (float y = CabinArt.FloorY + step * 0.5f; y < CabinArt.YLip; y += step)
                    {
                        if (!InsideAny(walls, new Vec3(x, y, z))) break;
                        top = y;
                    }

                    // Where the roof slab's underside is here
                    float underside = float.MaxValue;
                    for (float y = CabinArt.FloorY - 0.5f; y < CabinArt.YLip; y += step)
                    {
                        if (!Inside(roof, new Vec3(x, y, z))) continue;
                        underside = y;
                        break;
                    }

                    Assert.Less(underside, float.MaxValue, "no roof over the wall" + where);
                    Assert.Less(underside - top, 1f / 3f, "a gap to ride into under the roof" + where);
                }
            }
        }

        [Test]
        public void Cabin_RoofSlab_LiesOnTheRoofDownToTheEave()
        {
            CliffArt.RockCollider roof = CabinArt.RoofSlab();
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vec3 top = roof.Corner(sx, 1, sz);
                    Assert.AreEqual(CabinArt.RoofY(top.Z), top.Y, Tolerance, "the slab's top is the roof plane");
                    Assert.AreEqual(CabinArt.RoofHalfWidth, Math.Abs(top.X), Tolerance, "as wide as the roof");
                }
            }

            // Its downhill top edge is the eave, at the floor; its uphill end starts just below the ridge
            Vec3 eave = roof.Corner(1, 1, 1);
            Assert.AreEqual(CabinArt.EaveZ, eave.Z, Tolerance);
            Assert.AreEqual(CabinArt.FloorY, eave.Y, Tolerance);
            Vec3 start = roof.Corner(1, 1, -1);
            Assert.AreEqual(CabinArt.YLip - CabinArt.RoofSlabStart * MathF.Sin(CabinArt.RoofPitch * MathF.PI / 180f), start.Y, Tolerance);
        }

        [Test]
        public void Cabin_Stovepipe_StandsBesideTheDeckWhereNoSolidReaches()
        {
            List<CliffArt.RockCollider> boxes = CabinCrashSolids(1f);
            boxes.Add(CabinArt.RoofSlab());

            for (int variant = 0; variant < CabinArt.Variants; variant++)
            {
                ArtPart steel = Part(CabinArt.Build(variant), "steel");
                Assert.IsNotNull(steel, "cabin " + variant + " has a stovepipe");

                float sumX = 0f;
                foreach (Vec3 v in steel.Vertices) sumX += v.X;
                Assert.GreaterOrEqual(Math.Abs(sumX / steel.Vertices.Count), 3.8f, "cabin " + variant + ": the pipe stands at the deck's edge");

                // Drawn only: what shows above the roof is inside no box the builder makes
                int above = 0;
                foreach (Vec3 v in steel.Vertices)
                {
                    if (v.Y <= CabinArt.RoofY(v.Z) + 0.01f) continue;
                    above++;
                    foreach (CliffArt.RockCollider box in boxes)
                    {
                        Assert.IsFalse(Inside(box, v), $"cabin {variant}: a solid reaches the stovepipe at ({v.X}, {v.Y}, {v.Z})");
                    }
                }
                Assert.Greater(above, 0, "cabin " + variant + ": the pipe rises through the roof");
            }
        }

        [Test]
        public void Cabin_PlinthReachesBelowTheLowestEaveSnow()
        {
            // Snow 2.4 m below the entry along the eave: the plinth's foot is PlinthBelowSnow under it
            float depth = CabinArt.PlinthDepth(-2.4f);
            Assert.AreEqual(-2.4f - CabinArt.PlinthBelowSnow, CabinArt.FloorY - depth, 1e-5f);

            // Snow above the floor (a crest): the plinth keeps its least depth, buried
            Assert.AreEqual(CabinArt.MinPlinthDepth, CabinArt.PlinthDepth(CabinArt.FloorY + 1f));
            Assert.AreEqual(CabinArt.FloorY, CabinArt.RoofY(CabinArt.EaveZ), Tolerance, "the eave comes down to the floor");

            // The lodge's: from its floor down past its lowest snow, and never less than its least
            Assert.AreEqual(4.65f, LodgeArt.PlinthDepth(10.15f, 6f), 1e-5f);
            Assert.AreEqual(LodgeArt.MinPlinthDepth, LodgeArt.PlinthDepth(10.15f, 10.5f));

            Assert.AreEqual(5, CabinArt.EaveSampleX.Length);
            Assert.AreEqual(-CabinArt.RoofHalfWidth, CabinArt.EaveSampleX[0]);
            Assert.AreEqual(CabinArt.RoofHalfWidth, CabinArt.EaveSampleX[CabinArt.EaveSampleX.Length - 1]);
        }

        [Test]
        public void Lodge_StandsOnItsFloorInsideItsFootprintFacingTheRun()
        {
            for (int variant = 0; variant < LodgeArt.Variants; variant++)
            {
                Assert.IsTrue(LodgeArt.Build(variant).Bounds(out Vec3 min, out Vec3 max));
                string where = "lodge " + variant;
                Assert.AreEqual(0f, min.X + max.X, 0.01f, where + " is symmetric in x");
                Assert.GreaterOrEqual(min.Y, -Tolerance, where + ": nothing but the plinth below the floor");
                Assert.LessOrEqual(max.X, (float)StructureLayout.LodgeHalfAlong + 0.06f, where);
                Assert.AreEqual((float)StructureLayout.LodgeHalfAcross, max.Z, 0.01f, where + ": the deck's edge, toward the run (+Z)");
                Assert.GreaterOrEqual(min.Z, -(float)StructureLayout.LodgeHalfAcross - 0.1f, where);
            }

            var solids = new List<CliffArt.RockCollider>();
            LodgeArt.Solids(solids);
            Assert.AreEqual(4, solids.Count, "chimney, hall, attic and deck");
            var roofs = new List<CliffArt.RockCollider>();
            LodgeArt.Roofs(roofs);
            Assert.AreEqual(5, roofs.Count, "shingles and snow on both sides, and the deck's railing");

            // What stands under a roof stays out of the way of a rider on it; the chimney comes up through it
            foreach (CliffArt.RockCollider box in solids.GetRange(1, 3))
            {
                foreach (Vec3 p in Samples(box))
                {
                    if (p.Y < box.Centre.Y + box.HalfSize.Y - Tolerance) continue;
                    float over = float.NegativeInfinity;
                    foreach (CliffArt.RockCollider roof in roofs)
                    {
                        Vec3 away = p - roof.Centre;
                        if (Math.Abs(Vec3.Dot(away, roof.Right)) > roof.HalfSize.X + 0.05f || Math.Abs(Vec3.Dot(away, roof.Forward)) > roof.HalfSize.Z + 0.05f) continue;
                        over = Math.Max(over, roof.HalfSize.Y - Vec3.Dot(away, roof.Up));
                    }
                    Assert.GreaterOrEqual(over, 0.2f, $"under no roof at ({p.X}, {p.Y}, {p.Z})");
                }
            }
            solids.AddRange(roofs);
            foreach (CliffArt.RockCollider box in solids)
            {
                foreach (Vec3 p in Samples(box))
                {
                    string where = $" at ({p.X}, {p.Y}, {p.Z})";
                    Assert.LessOrEqual(Math.Abs(p.X), (float)StructureLayout.LodgeHalfAlong + 0.05f, "outside the footprint" + where);
                    Assert.LessOrEqual(Math.Abs(p.Z), (float)StructureLayout.LodgeHalfAcross + Tolerance, "outside the footprint" + where);
                    Assert.GreaterOrEqual(p.Y, -Tolerance, "below the floor" + where);
                }
            }

            // The plinth's box covers the hall, the deck and the chimney, from the floor down
            CliffArt.RockCollider plinth = LodgeArt.Plinth(2f);
            Assert.AreEqual(0f, plinth.Corner(1, 1, 1).Y, Tolerance);
            Assert.AreEqual(-2f, plinth.Corner(1, -1, 1).Y, Tolerance);
            Assert.GreaterOrEqual(plinth.HalfSize.Z, (float)StructureLayout.LodgeHalfAcross - Tolerance);
            Assert.GreaterOrEqual(plinth.HalfSize.X, LodgeArt.DeckHalfWidth - Tolerance);
        }

        [Test]
        public void LogRamp_ConstantsAreTheKickerFormulas()
        {
            Assert.AreEqual(4.5f, LogRampArt.Width);
            Assert.AreEqual(18f, LogRampArt.DeckAngle);
            Assert.AreEqual(5.5f, LogRampArt.SlopeLength);
            Assert.AreEqual(106f, LogRampArt.After);
            Assert.AreEqual(58f, LogRampArt.Gap);

            // As ParkFeatureBuilder.GetKickerDims works them out
            double angle = LogRampArt.DeckAngle * Math.PI / 180.0;
            double zLip = LogRampArt.SlopeLength * Math.Cos(angle);
            double yLip = LogRampArt.EntryY + LogRampArt.SlopeLength * Math.Sin(angle);
            double yBottom = -(0.25 * zLip + 0.5);
            double flare = (yLip - yBottom) / Math.Tan(30.0 * Math.PI / 180.0);
            Assert.AreEqual(zLip, LogRampArt.ZLip, 0.0005);
            Assert.AreEqual(yLip, LogRampArt.YLip, 0.0005);
            Assert.AreEqual(yBottom, LogRampArt.YBottom, 0.0005);
            Assert.AreEqual(flare, LogRampArt.Flare, 0.0005);
            Assert.AreEqual(LogRampArt.Width * 0.5 + flare, LogRampArt.BodyHalfWidth, 0.0005);
        }

        [Test]
        public void LogRamp_LogsLieFlatOnTheDeck()
        {
            // Nothing stands more than TrunkProud out of the deck plane, so the deck rides as snow
            float angle = LogRampArt.DeckAngle * MathF.PI / 180f;
            var normal = new Vec3(0f, MathF.Cos(angle), -MathF.Sin(angle));
            var entry = new Vec3(0f, LogRampArt.EntryY, 0f);
            ArtModel logs = LogRampArt.Build();

            foreach (string name in new[] { "bark", "cut" })
            {
                ArtPart part = Part(logs, name);
                Assert.IsNotNull(part, name);
                float highest = float.MinValue;
                foreach (Vec3 v in part.Vertices) highest = Math.Max(highest, Vec3.Dot(v - entry, normal));
                Assert.LessOrEqual(highest, LogRampArt.TrunkProud + Tolerance, name + " stands proud of the deck");
            }

            Assert.IsTrue(logs.Bounds(out Vec3 min, out Vec3 max));
            Assert.LessOrEqual(max.X, LogRampArt.Width * 0.5f + 0.5f, "the logs stay on the deck and its shoulders");
            Assert.GreaterOrEqual(min.X, -LogRampArt.Width * 0.5f - 0.5f);
        }
    }
}
