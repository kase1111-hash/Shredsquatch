using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// Cabins, lodges and log ramps are built in code, so their colliders, layers and tags can be
    /// checked in Edit Mode without a scene, and their seating on synthetic chunks: a lodge on a
    /// cross-fall, a cabin over a dip under its eave, and a cabin whose eave lies in the next
    /// chunk over rollers the straight-line carry past the edge would get wrong.
    /// </summary>
    [TestFixture]
    public class StructureBuilderTests
    {
        private const int IgnoreRaycastLayer = 2;
        private const int GroundLayer = 8;
        private const int ObstaclesLayer = 10;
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

        // A chunk at the world origin of the scene, whose snow at world (wx, wz) of the game is height(wx, wz)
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

        private static TerrainFeatureSettings NoFeatures()
        {
            return new TerrainFeatureSettings { Enabled = false };
        }

        private static TerrainFeatureSettings RollersOnly()
        {
            return new TerrainFeatureSettings
            {
                Chutes = false,
                Drops = false,
                ParkLines = false,
                Cliffs = false,
                Runs = false,
                Glacier = false,
                Structures = false,
                Relief = false,
                Hills = false
            };
        }

        // A box collider's corner (each sign -1 or 1) where it stands in the scene
        private static Vector3 Corner(BoxCollider box, int sx, int sy, int sz)
        {
            Vector3 local = box.center + Vector3.Scale(box.size * 0.5f, new Vector3(sx, sy, sz));
            return box.transform.TransformPoint(local);
        }

        private static IEnumerable<Vector3> Corners(BoxCollider box)
        {
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        yield return Corner(box, sx, sy, sz);
                    }
                }
            }
        }

        private static void AssertNoTreeOrRail(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                Assert.AreNotEqual("Tree", t.tag, t.name);
                Assert.AreNotEqual("Rail", t.tag, t.name);
            }
        }

        // The model under root: drawn only, on the default layer, its windows casting no shadow
        private static void AssertDrawnOnly(GameObject root, int maxRenderers, bool hasWindows)
        {
            Transform art = root.transform.Find("Art");
            Assert.IsNotNull(art, root.name + " has its model");
            Assert.AreEqual(0, art.GetComponentsInChildren<Collider>(true).Length, root.name + ": the model has no colliders");
            foreach (Transform part in art)
            {
                Assert.AreEqual(0, part.gameObject.layer, part.name + " is drawn like a prop");
            }

            if (hasWindows)
            {
                Transform windows = art.Find(LodgeArt.WindowPart);
                Assert.IsNotNull(windows, root.name + " has windows");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, windows.GetComponent<MeshRenderer>().shadowCastingMode, "windows cast no shadow");
            }

            Assert.LessOrEqual(root.GetComponentsInChildren<MeshRenderer>(true).Length, maxRenderers, root.name + " draw calls");
        }

        [Test]
        public void Cabin_IsADriftToRideAndBoxesToCrashInto()
        {
            var cabin = new Structure { Kind = StructureKind.Cabin, CellA = 2, CellB = 9, Variant = 2 };
            GameObject root = Track(StructureBuilder.BuildCabin(in cabin, 1.2f, null));
            Assert.AreEqual("CabinRamp_2_9", root.name);
            Assert.AreEqual(GroundLayer, root.layer);
            Assert.AreEqual(Vector3.one, root.transform.localScale);

            int triggers = 0;
            int drifts = 0;
            int roofs = 0;
            int rocks = 0;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger)
                {
                    triggers++;
                    Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                    Assert.AreEqual(IgnoreRaycastLayer, collider.gameObject.layer, collider.name);

                    RampZone zone = collider.GetComponent<RampZone>();
                    Assert.IsNotNull(zone, collider.name);
                    Assert.AreEqual(JumpController.RampType.CabinAFrame, zone.Ramp);
                    Assert.IsFalse(zone.AutoLaunch, "a cabin pops on the player's timed jump");
                    Assert.IsTrue(zone.Takeoff);
                    Assert.AreEqual(Constants.Launch.KickerMaxEntryAngle, zone.MaxEntryAngle);
                    Assert.AreEqual(Constants.Launch.DefaultMinSpeed, zone.MinSpeed);

                    Vector3 lip = collider.transform.localPosition;
                    Assert.AreEqual(0f, lip.x, 1e-4f);
                    Assert.AreEqual(CabinArt.YLip, lip.y, 1e-4f);
                    Assert.AreEqual(CabinArt.ZLip, lip.z, 1e-4f);
                }
                else if (collider is MeshCollider drift)
                {
                    drifts++;
                    Assert.IsTrue(drift.convex, collider.name);
                    Assert.AreEqual(GroundLayer, collider.gameObject.layer, collider.name);
                    Assert.AreEqual("Untagged", collider.tag, collider.name);
                    Assert.AreSame(StructureBuilder.CabinDriftMesh, drift.sharedMesh, "every cabin shares one drift mesh");
                }
                else
                {
                    Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                    var box = (BoxCollider)collider;
                    if (collider.gameObject.layer == GroundLayer)
                    {
                        // The roof a rider too slow to launch slides off: its top face is the roof plane
                        roofs++;
                        Assert.AreEqual("Untagged", collider.tag, collider.name);
                        for (int sx = -1; sx <= 1; sx += 2)
                        {
                            for (int sz = -1; sz <= 1; sz += 2)
                            {
                                Vector3 c = Corner(box, sx, 1, sz);
                                Assert.AreEqual(CabinArt.RoofY(c.z), c.y, 1e-3f, $"the roof's top at ({c.x}, {c.z})");
                            }
                        }
                    }
                    else
                    {
                        // A wall or the plinth: under the roof, from the lip to the eave
                        rocks++;
                        Assert.AreEqual(ObstaclesLayer, collider.gameObject.layer, collider.name);
                        Assert.AreEqual("Rock", collider.tag, collider.name);
                        foreach (Vector3 c in Corners(box))
                        {
                            string where = $"{collider.name} at ({c.x}, {c.y}, {c.z})";
                            Assert.GreaterOrEqual(c.z, CabinArt.ZLip - 1e-3f, where);
                            Assert.LessOrEqual(c.z, CabinArt.EaveZ + 1e-3f, where);
                            Assert.LessOrEqual(Mathf.Abs(c.x), CabinArt.RoofHalfWidth + 1e-3f, where);
                            Assert.LessOrEqual(c.y, CabinArt.RoofY(c.z) + 1e-3f, where);
                        }
                    }
                }
            }

            var walls = new List<CliffArt.RockCollider>();
            CabinArt.Walls(walls);
            Assert.AreEqual(1, triggers, "trigger colliders");
            Assert.AreEqual(1, drifts, "drift colliders");
            Assert.AreEqual(1, roofs, "roof colliders");
            Assert.AreEqual(walls.Count + 1, rocks, "the wall boxes and the plinth");

            // The plinth reaches the depth it was given below the floor
            BoxCollider plinth = root.transform.Find("CabinPlinth").GetComponent<BoxCollider>();
            Assert.AreEqual(CabinArt.FloorY, Corner(plinth, 1, 1, 1).y, 1e-3f);
            Assert.AreEqual(CabinArt.FloorY - 1.2f, Corner(plinth, 1, -1, 1).y, 1e-3f);

            AssertNoTreeOrRail(root);
            // The model's parts, the lip stripe and the takeoff band
            AssertDrawnOnly(root, 9, true);
        }

        [Test]
        public void LogRamp_IsAKickerWithLogsDrawnOnItsDeck()
        {
            GameObject root = Track(ParkFeatureBuilder.BuildKicker(ParkPiece.LogRamp, null));
            Assert.AreEqual("ParkKicker_LogRamp", root.name);

            int triggers = 0;
            int solids = 0;
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                Assert.AreNotEqual("Rock", collider.tag, collider.name);
                if (collider.isTrigger)
                {
                    triggers++;
                    Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                    Assert.AreEqual(IgnoreRaycastLayer, collider.gameObject.layer, collider.name);

                    RampZone zone = collider.GetComponent<RampZone>();
                    Assert.IsNotNull(zone, collider.name);
                    Assert.AreEqual(JumpController.RampType.LogRamp, zone.Ramp);
                    Assert.IsFalse(zone.AutoLaunch, "a log ramp pops on the player's timed jump");
                    Assert.IsTrue(zone.Takeoff);
                    Assert.AreEqual(LogRampArt.ZLip, collider.transform.localPosition.z, 1e-3f);
                    Assert.AreEqual(LogRampArt.YLip, collider.transform.localPosition.y, 1e-3f);
                }
                else
                {
                    solids++;
                    MeshCollider body = collider as MeshCollider;
                    Assert.IsNotNull(body, collider.name + " should be the deck's MeshCollider");
                    Assert.IsTrue(body.convex, collider.name);
                    Assert.AreEqual(GroundLayer, collider.gameObject.layer, collider.name);
                    Assert.AreEqual("Untagged", collider.tag, collider.name);
                }
            }

            Assert.AreEqual(1, solids, "solid colliders: the deck alone, the logs are drawn only");
            Assert.AreEqual(1, triggers, "trigger colliders");
            AssertNoTreeOrRail(root);
            // The model's parts, the lip stripe and the takeoff band
            AssertDrawnOnly(root, 6, false);

            // Flat on the deck: the logs cast no shadow
            foreach (MeshRenderer renderer in root.transform.Find("Art").GetComponentsInChildren<MeshRenderer>(true))
            {
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, renderer.shadowCastingMode, renderer.name);
            }
        }

        [Test]
        public void Lodge_IsBoxesToCrashInto_UnderARoofToRide()
        {
            var lodge = new Structure { Kind = StructureKind.Lodge, CellA = 1, CellB = 4, Side = 1, Yaw = -90f, Variant = 1 };
            GameObject root = Track(StructureBuilder.BuildLodge(in lodge, 2f, null));
            Assert.AreEqual("Lodge_1_4", root.name);

            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            Assert.AreEqual(10, colliders.Length, "chimney, hall, attic, deck and plinth; two slabs a side of the roof and the deck's railing");
            int roofs = 0, topped = 0;
            foreach (Collider collider in colliders)
            {
                Assert.IsInstanceOf<BoxCollider>(collider, collider.name);
                Assert.IsFalse(collider.isTrigger, collider.name);
                if (collider.name == "LodgeRoof")
                {
                    roofs++;
                    Assert.AreEqual(ParkFeatureBuilder.GroundLayer, collider.gameObject.layer);
                    Assert.AreEqual("Untagged", collider.tag);
                    Assert.AreEqual(0f, RoofDeck.Of(collider).Bounce, "a building has no spring");
                    continue;
                }
                Assert.AreEqual(ObstaclesLayer, collider.gameObject.layer, collider.name + " is on Obstacles, not Ground");
                Assert.AreEqual("Rock", collider.tag, collider.name);
                if (collider.GetComponent<RidableTop>() != null) topped++;
                if (collider.name == "LodgePlinth") continue;

                // Inside the footprint, on the floor or above it
                foreach (Vector3 c in Corners((BoxCollider)collider))
                {
                    string where = $"{collider.name} at ({c.x}, {c.y}, {c.z})";
                    Assert.LessOrEqual(Mathf.Abs(c.x), (float)StructureLayout.LodgeHalfAlong + 0.05f, where);
                    Assert.LessOrEqual(Mathf.Abs(c.z), (float)StructureLayout.LodgeHalfAcross + 1e-3f, where);
                    Assert.GreaterOrEqual(c.y, -1e-3f, where);
                }
            }

            Assert.AreEqual(5, roofs);
            Assert.AreEqual(3, topped, "all but the chimney and the plinth are under a roof");

            // Down on it from the sky: the snow by the ridge, the shingles at the eaves
            Physics.SyncTransforms();
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float x in new[] { 1f, 5.5f })
                {
                    Assert.IsTrue(Physics.Raycast(new Vector3(side * x, 14f, 0f), Vector3.down, out RaycastHit hit, 20f));
                    Assert.AreEqual("LodgeRoof", hit.collider.name);
                    Assert.AreEqual(LodgeArt.RoofPitch, Vector3.Angle(Vector3.up, hit.normal), 0.1f);
                    Assert.That(hit.point.y - LodgeArt.RoofY(x), Is.InRange(-0.01f, 0.32f));
                }
            }
            Assert.IsTrue(Physics.Raycast(new Vector3(0f, 14f, LodgeArt.ChimneyZ), Vector3.down, out RaycastHit chimney, 20f));
            Assert.AreEqual("Rock", chimney.collider.tag, "the chimney is still one to stay off");

            // The plinth hangs from the floor to the depth it was given
            BoxCollider plinth = root.transform.Find("LodgePlinth").GetComponent<BoxCollider>();
            Assert.AreEqual(0f, Corner(plinth, 1, 1, 1).y, 1e-3f);
            Assert.AreEqual(-2f, Corner(plinth, 1, -1, 1).y, 1e-3f);

            AssertNoTreeOrRail(root);
            AssertDrawnOnly(root, 10, true);
        }

        [Test]
        public void Lodge_OnACrossFall_HasAPlinthReachingTheSnow()
        {
            // 4 m of fall across the lodge's 22.8 m (world x, as it stands turned -90) on the grade
            var coord = new Vector2Int(0, 20);
            double crossFall = 4.0 / (2.0 * StructureLayout.LodgeHalfAcross);
            TerrainChunk chunk = MakeChunk(coord, (wx, wz) => -0.15 * wz - crossFall * wx);

            var lodge = new Structure
            {
                Kind = StructureKind.Lodge,
                X = 30.0,
                Z = coord.y * (double)ChunkSize + 10.0,
                Yaw = -90f,
                Side = 1,
                CellA = 3,
                CellB = 5
            };
            GameObject root = StructureBuilder.PlaceLodge(chunk, 1, NoFeatures(), in lodge, null);
            Assert.AreSame(chunk.transform, root.transform.parent);

            // Turned -90 its deck, model +Z, faces -X: toward a run on that side
            Vector3 facing = root.transform.TransformDirection(Vector3.forward);
            Assert.AreEqual(-1f, facing.x, 1e-4f);

            Transform plinth = root.transform.Find("LodgePlinth");
            Assert.IsNotNull(plinth);
            float floor = root.transform.position.y;
            float bottom = plinth.TransformPoint(new Vector3(0f, -1f, 0f)).y;
            Assert.Greater(floor - bottom, 4f + LodgeArt.FloorLift + LodgeArt.PlinthBelowSnow - 1e-3f, "the plinth spans the cross-fall");

            for (int i = 0; i <= 8; i++)
            {
                for (int k = 0; k <= 8; k++)
                {
                    float x = Mathf.Lerp(-LodgeArt.PlinthHalfX, LodgeArt.PlinthHalfX, i / 8f);
                    float z = Mathf.Lerp(-LodgeArt.PlinthHalfZ, LodgeArt.PlinthHalfZ, k / 8f);
                    Vector3 p = root.transform.TransformPoint(new Vector3(x, 0f, z));
                    float snow = chunk.SampleHeight(p.x, p.z);
                    Assert.GreaterOrEqual(floor, snow + LodgeArt.FloorLift - 1e-3f, $"the floor is above the snow at ({x}, {z})");
                    Assert.LessOrEqual(bottom, snow - LodgeArt.PlinthBelowSnow + 1e-3f, $"the plinth reaches under the snow at ({x}, {z})");
                }
            }
        }

        [Test]
        public void Cabin_OverADipUnderItsEave_HasAPlinthReachingTheSnow()
        {
            // A bowl 1.6 m deep and 24 m across under the middle of the downhill eave of a cabin
            // turned 20 degrees, on a 0.2 grade
            var coord = new Vector2Int(0, 20);
            const float yaw = 20f;
            double lipX = 10.0;
            double lipZ = coord.y * (double)ChunkSize + 15.0;
            double heading = yaw * Mathf.Deg2Rad;
            double eaveX = lipX + StructureLayout.CabinEave * System.Math.Sin(heading);
            double eaveZ = lipZ + StructureLayout.CabinEave * System.Math.Cos(heading);
            TerrainChunk chunk = MakeChunk(coord, (wx, wz) =>
            {
                double r = System.Math.Sqrt((wx - eaveX) * (wx - eaveX) + (wz - eaveZ) * (wz - eaveZ));
                double bowl = r < 12.0 ? 1.6 * 0.5 * (1.0 + System.Math.Cos(System.Math.PI * r / 12.0)) : 0.0;
                return -0.2 * wz - bowl;
            });

            var cabin = new Structure { Kind = StructureKind.Cabin, X = lipX, Z = lipZ, Yaw = yaw, CellA = 3, CellB = 4 };
            GameObject root = StructureBuilder.PlaceCabin(chunk, 1, NoFeatures(), in cabin, null);
            Transform t = root.transform;

            // The drift's entry edge sits just under the lowest snow across the deck
            for (int side = -1; side <= 1; side++)
            {
                Vector3 entry = t.TransformPoint(new Vector3(side * CabinArt.GableX, 0f, 0f));
                Assert.LessOrEqual(t.position.y, chunk.SampleHeight(entry.x, entry.z) - 0.02f + 1e-3f);
            }

            Transform plinth = t.Find("CabinPlinth");
            Assert.IsNotNull(plinth);
            float bottom = plinth.TransformPoint(new Vector3(0f, -1f, 0f)).y;
            // Deeper by most of the dip than on the plain grade (the 4 m mesh rounds the bowl's bottom)
            float plain = float.MaxValue;
            foreach (float x in CabinArt.EaveSampleX)
            {
                Vector3 p = t.TransformPoint(new Vector3(x, 0f, CabinArt.EaveZ));
                plain = Mathf.Min(plain, (float)(-0.2 * (coord.y * (double)ChunkSize + p.z)));
            }
            Assert.Greater(plinth.localScale.y, CabinArt.PlinthDepth(plain - t.position.y) + 0.8f, "the dip deepens the plinth");

            foreach (float x in CabinArt.EaveSampleX)
            {
                Vector3 p = t.TransformPoint(new Vector3(x, 0f, CabinArt.EaveZ));
                float snow = chunk.SampleHeight(p.x, p.z);
                Assert.LessOrEqual(bottom, snow - CabinArt.PlinthBelowSnow + 2e-3f, $"under the eave at {x}");
            }

            for (int i = 0; i <= 8; i++)
            {
                for (int k = 0; k <= 8; k++)
                {
                    float x = Mathf.Lerp(-CabinArt.RoofHalfWidth, CabinArt.RoofHalfWidth, i / 8f);
                    float z = Mathf.Lerp(CabinArt.ZLip, CabinArt.ZLip + CabinArt.PlinthLength, k / 8f);
                    Vector3 p = t.TransformPoint(new Vector3(x, 0f, z));
                    Assert.LessOrEqual(bottom, chunk.SampleHeight(p.x, p.z) + 1e-3f, $"the plinth reaches the snow at ({x}, {z})");
                }
            }
        }

        [Test]
        public void Cabin_WithItsEaveInTheNextChunkOverRollers_IsSeatedFromTheCarriedHeight()
        {
            const int seed = 1;
            const double grade = 0.2;
            TerrainFeatureSettings s = RollersOnly();

            // A chunk whose +Z edge runs through a full field of rollers
            Vector2Int coord = default;
            bool found = false;
            for (int cz = 4; cz <= 40 && !found; cz++)
            {
                for (int cx = -8; cx <= 8 && !found; cx++)
                {
                    if (!InRollerField(seed, cx, cz)) continue;
                    coord = new Vector2Int(cx, cz);
                    found = true;
                }
            }
            Assert.IsTrue(found, "no chunk edge in a full field of rollers");

            System.Func<double, double, double> truth = (wx, wz) => -grade * wz + TerrainFeatures.HeightOffset(seed, s, wx, wz);
            TerrainChunk chunk = MakeChunk(coord, truth);

            // The eave lies 9 m past the +Z edge, the entry 3.27 m inside it. Find where the edge's
            // straight line (GroundHeight) is off by more than 0.25 m out there, plinth unclamped.
            float entryZ = ChunkSize * 0.5f + 9f - CabinArt.EaveZ;
            float entryX = 0f;
            float carried = 0f;
            float straight = 0f;
            found = false;
            for (float x = -100f; x <= 100f && !found; x += 2f)
            {
                float h0 = Mathf.Min(ParkFeatureBuilder.StructureGroundHeight(chunk, seed, s, x, entryZ),
                    Mathf.Min(ParkFeatureBuilder.StructureGroundHeight(chunk, seed, s, x + CabinArt.GableX, entryZ),
                        ParkFeatureBuilder.StructureGroundHeight(chunk, seed, s, x - CabinArt.GableX, entryZ))) - 0.02f;

                float lowestCarried = float.MaxValue;
                float lowestStraight = float.MaxValue;
                foreach (float dx in CabinArt.EaveSampleX)
                {
                    lowestCarried = Mathf.Min(lowestCarried, ParkFeatureBuilder.StructureGroundHeight(chunk, seed, s, x + dx, entryZ + CabinArt.EaveZ));
                    lowestStraight = Mathf.Min(lowestStraight, ParkFeatureBuilder.GroundHeight(chunk, x + dx, entryZ + CabinArt.EaveZ));
                }

                bool unclamped = lowestCarried - h0 < CabinArt.FloorY - 0.05f && lowestStraight - h0 < CabinArt.FloorY - 0.05f;
                if (unclamped && Mathf.Abs(lowestCarried - lowestStraight) > 0.25f)
                {
                    entryX = x;
                    carried = lowestCarried;
                    straight = lowestStraight;
                    found = true;
                }
            }
            Assert.IsTrue(found, "no spot on the edge where the straight carry is off by 0.25 m");

            var cabin = new Structure
            {
                Kind = StructureKind.Cabin,
                X = coord.x * (double)ChunkSize + entryX,
                Z = coord.y * (double)ChunkSize + entryZ + StructureLayout.CabinZLip,
                Yaw = 0f
            };
            GameObject root = StructureBuilder.PlaceCabin(chunk, seed, s, in cabin, null);
            Transform plinth = root.transform.Find("CabinPlinth");
            Assert.IsNotNull(plinth);
            float bottom = plinth.TransformPoint(new Vector3(0f, -1f, 0f)).y;

            // The snow the next chunk will build there, from the same world-pure functions
            float lowestTruth = float.MaxValue;
            foreach (float dx in CabinArt.EaveSampleX)
            {
                double wx = coord.x * (double)ChunkSize + entryX + dx;
                double wz = coord.y * (double)ChunkSize + entryZ + CabinArt.EaveZ;
                lowestTruth = Mathf.Min(lowestTruth, (float)truth(wx, wz));
            }

            Assert.AreEqual(carried - CabinArt.PlinthBelowSnow, bottom, 2e-3f, "seated from the carried height");
            Assert.Greater(Mathf.Abs(bottom - (straight - CabinArt.PlinthBelowSnow)), 0.2f, "not from the straight-line carry");
            Assert.AreEqual(lowestTruth - CabinArt.PlinthBelowSnow, bottom, 0.1f, "where the next chunk's snow will be");
        }

        // Rollers at full weight all along the chunk's +Z edge and 16 m either side of it
        private static bool InRollerField(int seed, int cx, int cz)
        {
            double edge = cz * (double)ChunkSize + ChunkSize * 0.5;
            for (double x = -112.0; x <= 112.0; x += 16.0)
            {
                for (double dz = -16.0; dz <= 12.0; dz += 4.0)
                {
                    if (TerrainFeatures.RollerWeight(seed, cx * (double)ChunkSize + x, edge + dz) < 0.999) return false;
                }
            }
            return true;
        }
    }
}
