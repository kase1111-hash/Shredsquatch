using System.Collections.Generic;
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
    /// checked in EditMode without a scene or prefabs, and so can the park lines planned on a
    /// chunk built in code.
    /// </summary>
    [TestFixture]
    public class ParkFeatureBuilderTests
    {
        private const int GroundLayer = 8;
        private const int IgnoreRaycastLayer = 2;
        private const float ChunkSize = 256f;
        private const int ChunkResolution = 65;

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
        public void Kicker_HasGroundBodyAndAutoZone()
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
                    Assert.IsTrue(zone.AutoLaunch);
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
            Assert.AreEqual(88f, after);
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
                TerrainChunk chunk = MakeChunk(coord, (wx, wz) => -0.15 * wz + TerrainFeatures.HeightOffset(seed, s, wx, wz));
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
    }
}
