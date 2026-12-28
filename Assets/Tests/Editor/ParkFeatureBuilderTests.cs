using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Park pieces are built entirely in code, so their meshes, colliders and layers can be
    /// checked in EditMode without a scene or prefabs, and so can park lines laid on chunks
    /// built in code: kickers land clear of cabins and lodges, and the snow a line is ridden
    /// along, gaps and run-out included, stays clear of the forest and the ground items.
    /// </summary>
    [TestFixture]
    public class ParkFeatureBuilderTests
    {
        private const int GroundLayer = 8;
        private const int IgnoreRaycastLayer = 2;
        private const float ChunkSize = 256f;
        private const int ChunkResolution = 65;

        // How far either side of a line's axis its snow must be clear: half the widest deck (a 6 m kicker)
        private const float DeckHalfWidth = 3f;

        // How far either side of the axis no tree's middle stands: the lines' snow reaches 6 m
        // either side, and a tree is planted only where its middle is off it
        private const float TreeClear = 5f;

        // Chunks whose park lines cross the forest bands and the runs' margins, with only the park
        // lines and the runs switched on. Without the lines' snow, band trees would stand down a
        // long gap between two boxes and past the last (seed 2, chunk 8, 24), past a last box's
        // own 14 m (seed 2026), and with thicket trees and stumps between pieces (seed 3; seed 2,
        // chunk -6, 30).
        private static readonly (int Seed, Vector2Int Coord)[] LineChunks =
        {
            (2, new Vector2Int(8, 24)),
            (2026, new Vector2Int(3, 16)),
            (3, new Vector2Int(1, 10)),
            (2, new Vector2Int(-6, 30))
        };

        private readonly List<GameObject> _created = new List<GameObject>();
        private readonly List<Object> _meshes = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _created)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _created.Clear();

            // A chunk frees its mesh in OnDestroy, which Edit Mode never calls
            foreach (Object mesh in _meshes)
            {
                if (mesh != null) Object.DestroyImmediate(mesh);
            }
            _meshes.Clear();
        }

        private GameObject Track(GameObject go)
        {
            _created.Add(go);
            return go;
        }

        // A chunk at the world origin of the scene, whose snow at world (wx, wz) of the game is
        // height(wx, wz), as StructureBuilderTests builds one
        private TerrainChunk MakeChunk(Vector2Int coord, System.Func<double, double, double> height)
        {
            GameObject go = Track(new GameObject("TestChunk"));
            MeshFilter filter = go.AddComponent<MeshFilter>();
            TerrainChunk chunk = go.AddComponent<TerrainChunk>();
            chunk.Initialize(coord, ChunkSize, null);

            double spacing = ChunkSize / (ChunkResolution - 1);
            var heights = new float[ChunkResolution, ChunkResolution];
            for (int y = 0; y < ChunkResolution; y++)
            {
                for (int x = 0; x < ChunkResolution; x++)
                {
                    double wx = coord.x * (double)ChunkSize - ChunkSize * 0.5 + x * spacing;
                    double wz = coord.y * (double)ChunkSize - ChunkSize * 0.5 + y * spacing;
                    heights[x, y] = (float)height(wx, wz);
                }
            }

            chunk.GenerateMesh(heights, 1f, null);
            _meshes.Add(filter.sharedMesh);
            return chunk;
        }

        [Test]
        public void KickerMesh_FacesPointOutward()
        {
            ParkPiece[] kickers = { ParkPiece.KickerSmall, ParkPiece.KickerMedium, ParkPiece.KickerLarge, ParkPiece.LogRamp };
            foreach (ParkPiece piece in kickers)
            {
                Mesh mesh = ParkFeatureBuilder.GetKickerMesh(piece);
                Vector3[] vertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                Assert.Greater(triangles.Length, 0, $"{piece} has no triangles");

                Vector3 centroid = Vector3.zero;
                foreach (Vector3 v in vertices) centroid += v;
                centroid /= vertices.Length;

                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = vertices[triangles[i]];
                    Vector3 b = vertices[triangles[i + 1]];
                    Vector3 c = vertices[triangles[i + 2]];
                    Vector3 triangleCentroid = (a + b + c) / 3f;
                    float facing = Vector3.Dot(Vector3.Cross(b - a, c - a), triangleCentroid - centroid);
                    Assert.Greater(facing, 0f, $"{piece} triangle {i / 3} faces inward");
                }
            }
        }

        [Test]
        public void Kicker_HasGroundBodyAndTakeoffZone()
        {
            // Null materials must be tolerated
            GameObject root = Track(ParkFeatureBuilder.BuildKicker(ParkPiece.KickerSmall, null));
            ParkFeatureBuilder.GetKickerDims(ParkPiece.KickerSmall, out _, out float zLip, out _, out _, out _);

            Assert.AreEqual(Vector3.one, root.transform.localScale);

            int solids = 0;
            int triggers = 0;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                Assert.AreNotEqual("Tree", collider.tag, collider.name);
                Assert.AreNotEqual("Rock", collider.tag, collider.name);

                if (collider.isTrigger)
                {
                    triggers++;
                    Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                    Assert.AreEqual(IgnoreRaycastLayer, collider.gameObject.layer, collider.name);

                    RampZone zone = collider.GetComponent<RampZone>();
                    Assert.IsNotNull(zone, collider.name);
                    Assert.AreEqual(JumpController.RampType.SmallBump, zone.Ramp);
                    Assert.IsFalse(zone.AutoLaunch, "no auto-jump: the rider pops in the takeoff zone");
                    Assert.IsTrue(zone.Takeoff);
                    Assert.AreEqual(-zLip, zone.DeckStartLocalZ, 1e-3f, "the deck starts at the kicker's entry");
                    Assert.AreEqual(zLip, collider.transform.localPosition.z, 1e-4f);
                }
                else
                {
                    solids++;
                    MeshCollider body = collider as MeshCollider;
                    Assert.IsNotNull(body, $"{collider.name} should be the kicker's MeshCollider");
                    Assert.IsTrue(body.convex, collider.name);
                    Assert.AreEqual(GroundLayer, collider.gameObject.layer, collider.name);
                }
            }

            Assert.AreEqual(1, solids, "solid colliders");
            Assert.AreEqual(1, triggers, "trigger colliders");

            // The lime band before the lip is drawn only, and flat on the deck it casts no shadow
            Transform band = root.transform.Find("TakeoffBand");
            Assert.IsNotNull(band, "the kicker has its takeoff band");
            Assert.IsNotNull(band.GetComponent<MeshRenderer>());
            Assert.IsNull(band.GetComponent<Collider>());
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, band.GetComponent<MeshRenderer>().shadowCastingMode);
        }

        [Test]
        public void Box_IsGroundBoxesWithGrindSurface()
        {
            // Materials holder with every slot null must be tolerated too
            GameObject root = Track(ParkFeatureBuilder.BuildBox(ParkPiece.FunBox, new ParkMaterials()));

            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            Assert.Greater(colliders.Length, 0);
            foreach (Collider collider in colliders)
            {
                Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                Assert.IsFalse(collider.isTrigger, collider.name);
                Assert.AreEqual(GroundLayer, collider.gameObject.layer, collider.name);
            }

            GrindSurface surface = root.GetComponent<GrindSurface>();
            Assert.IsNotNull(surface);
            Assert.AreEqual(RailType.FunBox, surface.Type);
            Assert.AreEqual(3f, surface.DeckStartZ);
            Assert.AreEqual(15f, surface.DeckEndZ);
        }

        [Test]
        public void ABoxsBoards_WearTheSprayedSheet_AndAreMadeOnce([Values(ParkPiece.FunBox, ParkPiece.FlatBox, ParkPiece.DownBox)] ParkPiece piece)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var kicker = new Material(lit != null ? lit : Shader.Find("Standard"));
            var mats = new ParkMaterials { Kicker = kicker };
            GameObject first = Track(ParkFeatureBuilder.BuildBox(piece, mats)), second = Track(ParkFeatureBuilder.BuildBox(piece, mats));
            int decks = 0;
            foreach (MeshRenderer renderer in first.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.name.StartsWith("Deck"))
                {
                    Assert.AreSame(kicker, renderer.sharedMaterial, renderer.name + " is snow");
                    continue;
                }
                decks++;
                Assert.AreSame(mats.Boxes, renderer.sharedMaterial, renderer.name);
                Mesh mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
                Assert.AreSame(mesh, second.transform.Find(renderer.name).GetComponent<MeshFilter>().sharedMesh, renderer.name);
                // Drawn where it is ridden: the collider is the unit cube the mesh fills
                Assert.Less((mesh.bounds.size - Vector3.one).magnitude, 1e-3f, renderer.name);
                Assert.Less((mesh.bounds.center - renderer.GetComponent<BoxCollider>().center).magnitude, 1e-3f, renderer.name);
                Assert.Less((renderer.GetComponent<BoxCollider>().size - Vector3.one).magnitude, 1e-3f, renderer.name);
            }
            Assert.GreaterOrEqual(decks, 2);
            Assert.IsNotNull(mats.Boxes.mainTexture, "the sheet");
            Assert.Less(mats.Boxes.renderQueue, 2500, "solid");
            Object.DestroyImmediate(kicker);
        }

        [Test]
        public void GrindSurface_Math()
        {
            GameObject root = Track(ParkFeatureBuilder.BuildBox(ParkPiece.FunBox, null));
            root.transform.SetPositionAndRotation(new Vector3(10f, 5f, 20f), Quaternion.Euler(8f, 10f, 0f));
            GrindSurface surface = root.GetComponent<GrindSurface>();

            Vector3 onDeck = root.transform.TransformPoint(new Vector3(0.3f, 0.6f, 9f));
            Assert.IsTrue(surface.IsOnDeck(onDeck));
            Assert.AreEqual(0.5f, surface.GetProgress(onDeck), 1e-3f);
            Assert.AreEqual(0.3f, surface.LateralOffset(onDeck), 1e-3f);

            Vector3 pastEnd = root.transform.TransformPoint(new Vector3(0f, 0.6f, 20f));
            Assert.IsFalse(surface.IsOnDeck(pastEnd));
            Assert.AreEqual(1f, surface.GetProgress(pastEnd), 1e-6f);
        }

        [Test]
        public void Reservation_Contains()
        {
            var reservation = new ParkReservation
            {
                Origin = Vector2.zero,
                Dir = new Vector2(0f, 1f),
                Length = 10f,
                HalfWidthStart = 2f,
                HalfWidthEnd = 6f
            };

            Assert.IsTrue(reservation.Contains(0f, 5f));
            Assert.IsTrue(reservation.Contains(3.9f, 5f));
            Assert.IsFalse(reservation.Contains(4.5f, 5f));
            Assert.IsFalse(reservation.Contains(0f, -1f));
            Assert.IsFalse(reservation.Contains(0f, 11f));
        }

        [Test]
        public void LogRamp_IsAKickerOfItsOwnSize()
        {
            Assert.IsTrue(ParkFeatureBuilder.IsKicker(ParkPiece.LogRamp));
            Assert.IsFalse(ParkFeatureBuilder.IsKicker(ParkPiece.DownBox));

            ParkFeatureBuilder.GetKickerDims(ParkPiece.LogRamp, out float width, out float zLip, out float yLip, out float yBottom, out float flare);
            Assert.AreEqual(LogRampArt.Width, width);
            Assert.AreEqual(LogRampArt.ZLip, zLip, 1e-3f);
            Assert.AreEqual(LogRampArt.YLip, yLip, 1e-3f);
            Assert.AreEqual(LogRampArt.YBottom, yBottom, 1e-3f);
            Assert.AreEqual(LogRampArt.Flare, flare, 1e-3f);

            ParkFeatureBuilder.GetPieceSpacing(ParkPiece.LogRamp, out float footprint, out float after, out float gap, out float bodyHalfWidth);
            Assert.AreEqual(zLip, footprint, 1e-4f);
            Assert.AreEqual(LogRampArt.After, after);
            Assert.AreEqual(LogRampArt.Gap, gap);
            Assert.AreEqual(LogRampArt.BodyHalfWidth, bodyHalfWidth, 1e-3f);

            // The three kickers keep their sizes
            ParkFeatureBuilder.GetKickerDims(ParkPiece.KickerLarge, out width, out zLip, out _, out _, out _);
            Assert.AreEqual(6f, width);
            Assert.AreEqual(8.5f * Mathf.Cos(24f * Mathf.Deg2Rad), zLip, 1e-4f);
            ParkFeatureBuilder.GetPieceSpacing(ParkPiece.KickerMedium, out footprint, out after, out gap, out _);
            Assert.AreEqual(6.5f * Mathf.Cos(20f * Mathf.Deg2Rad), footprint, 1e-4f);
            Assert.AreEqual(120f, after);
            Assert.AreEqual(58f, gap);
        }

        [Test]
        public void PieceWeights_SumToOneInEveryTier()
        {
            for (int tier = 0; tier < 3; tier++)
            {
                float sum = 0f;
                foreach (ParkPiece piece in System.Enum.GetValues(typeof(ParkPiece)))
                {
                    float weight = ParkFeatureBuilder.PieceWeight(tier, piece);
                    Assert.GreaterOrEqual(weight, 0f, piece + " in tier " + tier);
                    sum += weight;
                }
                Assert.AreEqual(1f, sum, 1e-5f, "tier " + tier);
            }

            Assert.AreEqual(0f, ParkFeatureBuilder.PieceWeight(0, ParkPiece.LogRamp), "no log ramps on the tutorial slopes");
            Assert.AreEqual(0.15f, ParkFeatureBuilder.PieceWeight(1, ParkPiece.LogRamp), 1e-6f);
            Assert.AreEqual(0.15f, ParkFeatureBuilder.PieceWeight(2, ParkPiece.LogRamp), 1e-6f);
        }

        [Test]
        public void Kickers_LandClearOfCabinsAndLodges()
        {
            // Seed 42 with the default features, chunks (3, 17) to (5, 17), on the slope's grade and
            // the terrain features' shapes. Chunk (4, 17)'s first park line planned a medium kicker
            // with a lodge 16 m past its lip, between the rows BlocksPark is sampled on; the chunks
            // either side build kickers.
            const int seed = 42;
            const int row = 17;
            const int zoneTier = 1;     // 4.35 km down: the forest
            var s = new TerrainFeatureSettings();

            var owned = new List<Structure>();
            StructureLayout.StructuresInRect(seed, s, 4 * ChunkSize - ChunkSize * 0.5, row * ChunkSize - ChunkSize * 0.5,
                4 * ChunkSize + ChunkSize * 0.5, row * ChunkSize + ChunkSize * 0.5, owned);
            Assert.IsTrue(owned.Exists(st => st.Kind == StructureKind.Lodge), "chunk (4, 17) has its lodge");

            int kickers = 0;
            for (int cx = 3; cx <= 5; cx++)
            {
                var coord = new Vector2Int(cx, row);
                TerrainChunk chunk = MakeChunk(coord, (wx, wz) => -CourseMap.Drop(wz) + TerrainFeatures.HeightOffset(seed, s, wx, wz));
                var reservations = new List<ParkReservation>();
                ParkFeatureBuilder.SpawnChunkFeatures(chunk, seed, s, zoneTier, null, reservations);

                int built = 0;
                foreach (Transform child in chunk.transform)
                {
                    if (child.name.StartsWith("ParkKicker_", System.StringComparison.Ordinal)) built++;
                }

                // A kicker reserves its body and its landing; only a landing widens
                int landings = 0;
                double originX = cx * (double)ChunkSize, originZ = row * (double)ChunkSize;
                foreach (ParkReservation landing in reservations)
                {
                    if (!(landing.HalfWidthEnd > landing.HalfWidthStart)) continue;
                    landings++;

                    var right = new Vector2(landing.Dir.y, -landing.Dir.x);
                    Vector2 end = landing.Origin + landing.Dir * landing.Length;
                    Vector2[] corners =
                    {
                        landing.Origin - right * landing.HalfWidthStart,
                        landing.Origin + right * landing.HalfWidthStart,
                        end + right * landing.HalfWidthEnd,
                        end - right * landing.HalfWidthEnd
                    };
                    var fan = new double[8];
                    for (int k = 0; k < 4; k++)
                    {
                        fan[2 * k] = originX + corners[k].x;
                        fan[2 * k + 1] = originZ + corners[k].y;
                    }
                    string where = $"chunk ({cx}, {row}): the landing from ({landing.Origin.x:F1}, {landing.Origin.y:F1})";
                    Assert.IsFalse(StructureLayout.MeetsSolid(seed, s, fan, StructureLayout.CabinLandingMargin), where);

                    // And point by point, every half metre over the fan
                    for (float t = 0f; t <= landing.Length; t += 0.5f)
                    {
                        float half = Mathf.Lerp(landing.HalfWidthStart, landing.HalfWidthEnd, t / landing.Length);
                        for (float a = -half; a <= half; a += 0.5f)
                        {
                            Vector2 p = landing.Origin + landing.Dir * t + right * a;
                            if (StructureLayout.Blocks(seed, s, originX + p.x, originZ + p.y))
                            {
                                Assert.Fail($"{where}: a solid at ({p.x:F1}, {p.y:F1})");
                            }
                        }
                    }
                }

                Assert.AreEqual(built, landings, $"chunk ({cx}, {row}): a landing for each kicker");
                kickers += built;
            }
            Assert.Greater(kickers, 0, "kickers built");
        }

        [Test]
        public void EveryPiece_SeatsOnTheMainSlope()
        {
            // Below the bunny slope the mountain falls 0.23 m a metre (CourseMap.MainGrade). Every
            // piece that builds on the 0.15 slope builds there too, where it did and turned as it
            // was: no kicker's bottom floats under its lip and no box pitches past its limit. The
            // chunks, from the tutorial slopes to the extreme zone, build every kind of piece.
            TerrainFeatureSettings settings = LinesAndRuns();
            var kinds = new HashSet<string>();
            int pieces = 0;
            foreach (int seed in new[] { 2, 2026 })
            {
                foreach (int row in new[] { 1, 9, 21, 24 })
                {
                    for (int column = -1; column <= 1; column++)
                    {
                        var coord = new Vector2Int(column, row);
                        string where = "seed " + seed + ", chunk " + coord;
                        TerrainChunk bunny = MakeSlope(coord);
                        TerrainChunk main = MakeSlope(coord, (float)CourseMap.MainGrade);
                        ParkFeatureBuilder.SpawnChunkFeatures(bunny, seed, settings, Tier(coord), null, new List<ParkReservation>());
                        ParkFeatureBuilder.SpawnChunkFeatures(main, seed, settings, Tier(coord), null, new List<ParkReservation>());

                        Assert.AreEqual(bunny.transform.childCount, main.transform.childCount, where);
                        for (int i = 0; i < main.transform.childCount; i++)
                        {
                            Transform a = bunny.transform.GetChild(i);
                            Transform b = main.transform.GetChild(i);
                            Assert.AreEqual(a.name, b.name, where);
                            Assert.AreEqual(a.localPosition.x, b.localPosition.x, 1e-4f, where + ": " + b.name);
                            Assert.AreEqual(a.localPosition.z, b.localPosition.z, 1e-4f, where + ": " + b.name);

                            // The same heading (a box is pitched with the slope, so compare it flat)
                            Vector3 fa = a.localRotation * Vector3.forward;
                            Vector3 fb = b.localRotation * Vector3.forward;
                            Vector2 headingA = new Vector2(fa.x, fa.z).normalized;
                            Vector2 headingB = new Vector2(fb.x, fb.z).normalized;
                            Assert.Less(Vector2.Distance(headingA, headingB), 1e-4f, where + ": " + b.name);

                            string kind = PieceKind(b.name, "ParkKicker_") ?? PieceKind(b.name, "ParkBox_");
                            if (kind == null) continue;
                            kinds.Add(kind);
                            pieces++;
                        }
                    }
                }
            }

            foreach (ParkPiece piece in System.Enum.GetValues(typeof(ParkPiece)))
            {
                Assert.IsTrue(kinds.Contains(piece.ToString()), piece + " built on the main slope");
            }
            Assert.Greater(pieces, 60);
        }

        [Test]
        public void ParkLines_NoteTheirSnow_WithoutMovingAPiece()
        {
            TerrainFeatureSettings settings = LinesAndRuns();
            foreach ((int seed, Vector2Int coord) in LineChunks)
            {
                string where = "seed " + seed + ", chunk " + coord;

                // Built without a list for the lines, and with one: the pieces and their
                // reservations come out the same
                TerrainChunk before = MakeSlope(coord);
                var beforeReservations = new List<ParkReservation>();
                ParkFeatureBuilder.SpawnChunkFeatures(before, seed, settings, Tier(coord), null, beforeReservations);

                TerrainChunk chunk = MakeSlope(coord);
                var reservations = new List<ParkReservation>();
                var ridden = new List<ParkReservation>();
                ParkFeatureBuilder.SpawnChunkFeatures(chunk, seed, settings, Tier(coord), null, reservations, ridden);

                Assert.AreEqual(before.transform.childCount, chunk.transform.childCount, where);
                for (int i = 0; i < chunk.transform.childCount; i++)
                {
                    Transform a = before.transform.GetChild(i);
                    Transform b = chunk.transform.GetChild(i);
                    Assert.AreEqual(a.name, b.name, where);
                    Assert.AreEqual(a.localPosition, b.localPosition, where + ": " + b.name);
                    Assert.AreEqual(a.localRotation, b.localRotation, where + ": " + b.name);
                }

                Assert.AreEqual(beforeReservations.Count, reservations.Count, where);
                for (int i = 0; i < reservations.Count; i++)
                {
                    Assert.AreEqual(beforeReservations[i], reservations[i], where + ": reservation " + i);
                }

                // One stretch for each line, over all its snow; the pieces' own reservations
                // leave some of that open
                List<BuiltLine> lines = BuiltLines(chunk);
                Assert.Greater(lines.Count, 0, where);
                Assert.AreEqual(lines.Count, ridden.Count, where);

                int open = 0;
                foreach (BuiltLine line in lines)
                {
                    for (float along = 0.05f; along < line.Length - 0.05f; along += 0.5f)
                    {
                        for (int k = -2; k <= 2; k++)
                        {
                            Vector2 p = line.Origin + line.Dir * along + line.Right * (k * DeckHalfWidth * 0.5f);
                            if (!Covers(ridden, p)) Assert.Fail(where + ": " + along.ToString("F1") + " m down a line, " + p);
                            if (!Covers(reservations, p)) open++;
                        }
                    }
                }
                Assert.Greater(open, 0, where + ": the pieces' reservations alone cover the lines");
            }
        }

        [Test]
        public void ForestAndGroundItems_KeepOffTheParkLines()
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            System.Type type = typeof(TerrainGenerator);
            MethodInfo spawnPark = type.GetMethod("SpawnParkFeatures", Private);
            MethodInfo forestBlocked = type.GetMethod("ForestBlocked", Private);
            MethodInfo itemsBlocked = type.GetMethod("ItemsBlocked", Private);
            System.Type zoneType = type.GetNestedType("TerrainZone", BindingFlags.NonPublic);
            Assert.IsNotNull(spawnPark);
            Assert.IsNotNull(forestBlocked);
            Assert.IsNotNull(itemsBlocked);
            Assert.IsNotNull(zoneType);

            TerrainFeatureSettings settings = LinesAndRuns();
            int treesBetween = 0, treesPast = 0, itemsOn = 0;
            foreach ((int seed, Vector2Int coord) in LineChunks)
            {
                string where = "seed " + seed + ", chunk " + coord;
                TerrainChunk chunk = MakeSlope(coord);

                // The generator lays the chunk's park lines out into its own lists, as it does
                // before the forest and the ground items go in
                TerrainGenerator generator = Track(new GameObject("TestGenerator")).AddComponent<TerrainGenerator>();
                type.GetField("_seed", Private).SetValue(generator, seed);
                type.GetField("_features", Private).SetValue(generator, settings);
                spawnPark.Invoke(generator, new object[] { chunk, System.Enum.ToObject(zoneType, Tier(coord)) });

                var parkLines = (List<ParkReservation>)type.GetField("_parkLines", Private).GetValue(generator);
                var treeTest = (System.Func<TerrainChunk, float, float, bool>)System.Delegate.CreateDelegate(
                    typeof(System.Func<TerrainChunk, float, float, bool>), generator, forestBlocked);
                var itemTest = (System.Func<TerrainChunk, float, float, bool>)System.Delegate.CreateDelegate(
                    typeof(System.Func<TerrainChunk, float, float, bool>), generator, itemsBlocked);

                double originX = coord.x * (double)ChunkSize;
                double originZ = coord.y * (double)ChunkSize;
                System.Func<double, double, bool> treeBlocked = (x, z) => treeTest(chunk, (float)(x - originX), (float)(z - originZ));
                System.Func<double, double, bool> itemBlocked = (x, z) => itemTest(chunk, (float)(x - originX), (float)(z - originZ));

                List<BuiltLine> lines = BuiltLines(chunk);
                Assert.Greater(lines.Count, 0, where);
                Assert.AreEqual(lines.Count, parkLines.Count, where);

                // Nothing stands on a line from its first entry to the end of its last piece's
                // run-out, no tree's middle within TreeClear of its axis and no item within a deck's
                // half width: not between the pieces, where their reservations leave gaps, nor past them
                foreach (ForestLayout.Tree tree in PlanForest(seed, settings, coord, treeBlocked))
                {
                    foreach (BuiltLine line in lines)
                    {
                        Vector2 p = new Vector2((float)(tree.X - originX), (float)(tree.Z - originZ));
                        if (OnRiddenSnow(line, p, TreeClear)) Assert.Fail(where + ": a " + tree.Species + " stands on a park line at " + p);
                    }
                }

                foreach (GroundItemsLayout.Item item in PlanItems(seed, settings, coord, itemBlocked))
                {
                    foreach (BuiltLine line in lines)
                    {
                        if (ItemOnLine(item, line, originX, originZ))
                        {
                            Assert.Fail(where + ": a " + item.Kind + " stands on a park line at ("
                                + (item.X - originX).ToString("F1") + ", " + (item.Z - originZ).ToString("F1") + ")");
                        }
                    }
                }

                // Without the lines' snow, trees and items stand on these lines: the chunks test something
                var kept = new List<ParkReservation>(parkLines);
                parkLines.Clear();
                foreach (ForestLayout.Tree tree in PlanForest(seed, settings, coord, treeBlocked))
                {
                    foreach (BuiltLine line in lines)
                    {
                        Vector2 p = new Vector2((float)(tree.X - originX), (float)(tree.Z - originZ));
                        if (!OnRiddenSnow(line, p)) continue;
                        if (Vector2.Dot(p - line.Origin, line.Dir) > line.LastEnd) treesPast++;
                        else treesBetween++;
                    }
                }
                foreach (GroundItemsLayout.Item item in PlanItems(seed, settings, coord, itemBlocked))
                {
                    foreach (BuiltLine line in lines)
                    {
                        if (ItemOnLine(item, line, originX, originZ)) itemsOn++;
                    }
                }
                parkLines.AddRange(kept);
            }

            Assert.Greater(treesBetween, 0, "trees between the pieces without the lines' snow");
            Assert.Greater(treesPast, 0, "trees past the last pieces without the lines' snow");
            Assert.Greater(itemsOn, 0, "ground items on the lines without the lines' snow");
        }

        /// <summary>A park line as its pieces stand on a chunk (chunk-local).</summary>
        private sealed class BuiltLine
        {
            public Vector2 Origin;      // its first piece's entry
            public Vector2 Dir;         // down the line
            public float LastEnd;       // where its last piece ends, along the line from Origin
            public float Length;        // the end of that piece's run-out: its gap to where a next entry could come
            public Vector2 Right => new Vector2(Dir.y, -Dir.x);
        }

        // The stand-in for the generator's grove noise the forest tests use: groves that come and
        // go over a hundred metres or so, from 0 to 1
        private static double Groves(double x, double z)
        {
            return 0.5 + 0.5 * System.Math.Sin(x / 83.0 + 0.4) * System.Math.Cos(z / 67.0 - 1.1);
        }

        // The park lines and the runs, and nothing else that shapes the slope or takes ground (the
        // chairlifts, slalom courses, crags, A-frames, snow belts and the huts at the start take ground beside the runs, where these chunks' forest is)
        private static TerrainFeatureSettings LinesAndRuns()
        {
            return new TerrainFeatureSettings
            {
                Rollers = false,
                Chutes = false,
                Drops = false,
                Cliffs = false,
                Glacier = false,
                Structures = false,
                Relief = false,
                Hills = false,
                Lifts = false,
                Slalom = false,
                Crags = false,
                AFrames = false,
                SnowBelts = false,
                JumpGaps = false,
                GreatRocks = false,
                BigRides = false,
                SnowTunnels = false,
                Summit = false
            };
        }

        // The zone tier TerrainGenerator gives a chunk this far down the mountain
        private static int Tier(Vector2Int coord)
        {
            float km = coord.y * ChunkSize / 1000f;
            return km < 2f ? 0 : (km < 5f ? 1 : 2);
        }

        // A chunk of plain slope falling grade metres a metre toward +Z (the bunny slope's 0.15
        // unless given), on which every piece whose footprint is clear builds
        private TerrainChunk MakeSlope(Vector2Int coord, float grade = 0.15f)
        {
            GameObject go = Track(new GameObject("TestChunk"));
            MeshFilter filter = go.AddComponent<MeshFilter>();
            TerrainChunk chunk = go.AddComponent<TerrainChunk>();
            chunk.Initialize(coord, ChunkSize, null);

            float spacing = ChunkSize / (ChunkResolution - 1);
            var heights = new float[ChunkResolution, ChunkResolution];
            for (int y = 0; y < ChunkResolution; y++)
            {
                for (int x = 0; x < ChunkResolution; x++)
                {
                    heights[x, y] = -grade * (y * spacing - ChunkSize * 0.5f);
                }
            }

            chunk.GenerateMesh(heights, 1f, null);
            _meshes.Add(filter.sharedMesh);
            return chunk;
        }

        /// <summary>
        /// The chunk's park lines, read from its pieces: each piece's root stands on its entry,
        /// turned down its line, and is named after the piece. Pieces on one line share its
        /// direction and axis; lines start and end 40 m apart.
        /// </summary>
        private static List<BuiltLine> BuiltLines(TerrainChunk chunk)
        {
            var lines = new List<BuiltLine>();
            var firsts = new List<float>();
            var lasts = new List<float>();
            var lastPieces = new List<ParkPiece>();
            foreach (Transform child in chunk.transform)
            {
                string kind = PieceKind(child.name, "ParkKicker_") ?? PieceKind(child.name, "ParkBox_");
                if (kind == null) continue;

                var piece = (ParkPiece)System.Enum.Parse(typeof(ParkPiece), kind);
                var entry = new Vector2(child.localPosition.x, child.localPosition.z);
                Vector3 forward = child.localRotation * Vector3.forward;
                Vector2 dir = new Vector2(forward.x, forward.z).normalized;

                int index = -1;
                for (int i = 0; i < lines.Count && index < 0; i++)
                {
                    Vector2 offset = entry - lines[i].Origin;
                    if (Vector2.Dot(dir, lines[i].Dir) > 0.9999f && Mathf.Abs(offset.x * dir.y - offset.y * dir.x) < 0.05f) index = i;
                }
                if (index < 0)
                {
                    lines.Add(new BuiltLine { Origin = entry, Dir = dir });
                    firsts.Add(0f);
                    lasts.Add(0f);
                    lastPieces.Add(piece);
                    index = lines.Count - 1;
                }

                // Along the line from the piece that came first
                float along = Vector2.Dot(entry - lines[index].Origin, lines[index].Dir);
                if (along < firsts[index]) firsts[index] = along;
                if (along >= lasts[index])
                {
                    lasts[index] = along;
                    lastPieces[index] = piece;
                }
            }

            for (int i = 0; i < lines.Count; i++)
            {
                ParkFeatureBuilder.GetPieceSpacing(lastPieces[i], out float footprint, out _, out float gap, out _);
                BuiltLine line = lines[i];
                line.Origin += line.Dir * firsts[i];
                line.LastEnd = lasts[i] - firsts[i] + footprint;
                line.Length = line.LastEnd + gap;
            }
            return lines;
        }

        // What follows a piece root's prefix (the piece), or null for a name without it
        private static string PieceKind(string name, string prefix)
        {
            return name.StartsWith(prefix, System.StringComparison.Ordinal) ? name.Substring(prefix.Length) : null;
        }

        private static bool Covers(List<ParkReservation> reservations, Vector2 p)
        {
            for (int i = 0; i < reservations.Count; i++)
            {
                if (reservations[i].Contains(p.x, p.y)) return true;
            }
            return false;
        }

        // On the snow a line is ridden along: from its first entry to the end of its last
        // piece's run-out, and within halfWidth (a deck's half width unless given) of its axis
        private static bool OnRiddenSnow(BuiltLine line, Vector2 p, float halfWidth = DeckHalfWidth)
        {
            Vector2 offset = p - line.Origin;
            float along = Vector2.Dot(offset, line.Dir);
            return along >= 0f && along <= line.Length && Mathf.Abs(Vector2.Dot(offset, line.Right)) <= halfWidth;
        }

        // Any of an item's footprint (its middle, corners and the middles of its sides), or of
        // the rails a fence post carries to the next, on a line's snow
        private static bool ItemOnLine(GroundItemsLayout.Item item, BuiltLine line, double originX, double originZ)
        {
            for (int k = 0; k < 9; k++)
            {
                double along = item.HalfLength * (k % 3 - 1);
                double across = item.HalfWidth * (k / 3 - 1);
                double x = item.X + item.DirX * along + item.DirZ * across;
                double z = item.Z + item.DirZ * along - item.DirX * across;
                if (OnRiddenSnow(line, new Vector2((float)(x - originX), (float)(z - originZ)))) return true;
            }

            if (item.Kind == GroundItemsLayout.ItemKind.Post && item.Spans)
            {
                for (int i = 1; i < 8; i++)
                {
                    double t = i / 8.0;
                    double x = item.X + (item.NextX - item.X) * t;
                    double z = item.Z + (item.NextZ - item.Z) * t;
                    if (OnRiddenSnow(line, new Vector2((float)(x - originX), (float)(z - originZ)))) return true;
                }
            }
            return false;
        }

        // The forest's trees in the chunk, planned as TerrainGenerator.AddForest plans them
        private static List<ForestLayout.Tree> PlanForest(int seed, TerrainFeatureSettings s, Vector2Int coord,
            System.Func<double, double, bool> blocked)
        {
            double originX = coord.x * (double)ChunkSize;
            double originZ = coord.y * (double)ChunkSize;
            double half = ChunkSize * 0.5;
            var trees = new List<ForestLayout.Tree>();
            ForestLayout.Plan(seed, s, originX - half, originZ - half, originX + half, originZ + half, Groves, blocked, trees);
            return trees;
        }

        // The chunk's ground items, planned as TerrainGenerator.AddGroundItems plans them
        private static List<GroundItemsLayout.Item> PlanItems(int seed, TerrainFeatureSettings s, Vector2Int coord,
            System.Func<double, double, bool> blocked)
        {
            var items = new List<GroundItemsLayout.Item>();
            GroundItemsLayout.Plan(seed, s, coord.x, coord.y, ChunkSize, Groves, blocked, items);
            return items;
        }
    }
}
