using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Shredsquatch.Art;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.Editor
{
    /// <summary>
    /// The scattered rails as TerrainGenerator.SpawnRails builds them: contact grind lines pitched
    /// to the snow with a ride-on ramp. They draw from the seeded stream exactly as the old prefab
    /// rails did, so everything placed after them stays where it was.
    /// </summary>
    [TestFixture]
    public class ScatteredRailsTests
    {
        private const float ChunkSize = 256f;
        private const int ChunkResolution = 65;
        private const float Grade = 0.23f;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        private T Track<T>(T o) where T : Object
        {
            _created.Add(o);
            return o;
        }

        // A plain chunk whose snow falls Grade a metre toward +Z
        private TerrainChunk MakeSlope(Vector2Int coord)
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
                    heights[x, y] = -Grade * (y * spacing - ChunkSize * 0.5f);
                }
            }
            chunk.GenerateMesh(heights, 1f, null);
            Track(filter.sharedMesh);
            return chunk;
        }

        // A chunk row whose whole length the course leaves to the scatter (no town, couloir, tree line or mogul field)
        private static int ScatterRow()
        {
            for (int row = 2; row < 200; row++)
            {
                bool clear = true;
                for (double z = row * ChunkSize - ChunkSize * 0.5; z <= row * ChunkSize + ChunkSize * 0.5; z += 8.0)
                {
                    CourseSection s = CourseMap.SectionAt(z);
                    if (s == CourseSection.Town || s == CourseSection.Couloir || s == CourseSection.TreeLine || s == CourseSection.Moguls)
                    {
                        clear = false;
                        break;
                    }
                }
                if (clear) return row;
            }
            Assert.Fail("no chunk row is left to the scatter");
            return 0;
        }

        private GameObject[] RailPrefabs()
        {
            var prefabs = new GameObject[3];
            string[] names = { "Rail_Fence", "Rail_Pipe", "Rail_Metal" };
            for (int i = 0; i < 3; i++)
            {
                prefabs[i] = Track(new GameObject(names[i]));
                prefabs[i].AddComponent<MeshRenderer>();
            }
            return prefabs;
        }

        private struct Run
        {
            public TerrainChunk Chunk;
            public TerrainGenerator Generator;
            public int ReservationsBefore;
            public int ReservationsAfter;
        }

        private Run SpawnRails(int seed, Vector2Int coord, GameObject[] prefabs)
        {
            System.Type type = typeof(TerrainGenerator);
            MethodInfo spawn = type.GetMethod("SpawnRails", Private);
            System.Type zoneType = type.GetNestedType("TerrainZone", BindingFlags.NonPublic);
            Assert.IsNotNull(spawn);
            Assert.IsNotNull(zoneType);

            TerrainChunk chunk = MakeSlope(coord);
            TerrainGenerator generator = Track(new GameObject("TestGenerator")).AddComponent<TerrainGenerator>();
            type.GetField("_seededRandom", Private).SetValue(generator, new System.Random(seed));
            type.GetField("_railPrefabs", Private).SetValue(generator, prefabs);
            type.GetField("_chunkSize", Private).SetValue(generator, ChunkSize);
            var reservations = (List<ParkReservation>)type.GetField("_reservations", Private).GetValue(generator);

            var run = new Run { Chunk = chunk, Generator = generator, ReservationsBefore = reservations.Count };
            spawn.Invoke(generator, new object[] { chunk, null, System.Enum.Parse(zoneType, "Extreme") });
            run.ReservationsAfter = reservations.Count;
            return run;
        }

        private static List<GrindSurface> Rails(TerrainChunk chunk)
        {
            var rails = new List<GrindSurface>();
            foreach (Transform child in chunk.transform)
            {
                if (!child.name.StartsWith("Rail_")) continue;
                GrindSurface line = child.GetComponent<GrindSurface>();
                Assert.IsNotNull(line, child.name + " is a grind line");
                rails.Add(line);
            }
            return rails;
        }

        [Test]
        public void SpawnRails_DrawsTheSeededStreamAsBefore()
        {
            int row = ScatterRow();
            GameObject[] prefabs = RailPrefabs();
            for (int seed = 1; seed <= 40; seed++)
            {
                Run run = SpawnRails(seed, new Vector2Int(seed % 3 - 1, row), prefabs);

                // The old prefab rails' draws, slot by slot (Extreme has three)
                var replay = new System.Random(seed);
                for (int slot = 0; slot < 3; slot++)
                {
                    if (replay.NextDouble() > 0.25) continue;
                    replay.NextDouble();
                    replay.NextDouble();
                    replay.Next(-30, 30);
                    replay.Next(0, 3);
                }

                var stream = (System.Random)typeof(TerrainGenerator).GetField("_seededRandom", Private).GetValue(run.Generator);
                Assert.AreEqual(replay.Next(), stream.Next(), "seed " + seed);
            }
        }

        [Test]
        public void SpawnRails_BuildsPitchedLinesThatKeepOffEachOther()
        {
            int row = ScatterRow();
            GameObject[] prefabs = RailPrefabs();
            int built = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                Run run = SpawnRails(seed, new Vector2Int(seed % 3 - 1, row), prefabs);
                List<GrindSurface> rails = Rails(run.Chunk);
                Assert.AreEqual(rails.Count, run.ReservationsAfter - run.ReservationsBefore, "seed " + seed + ": one reservation a rail");

                var reservations = (List<ParkReservation>)typeof(TerrainGenerator).GetField("_reservations", Private).GetValue(run.Generator);
                for (int r = 0; r < rails.Count; r++)
                {
                    GrindSurface line = rails[r];
                    string where = "seed " + seed + ": " + line.name;
                    RailKind kind = RailArt.KindOf(line.name);
                    RailSpec spec = RailArt.Spec(kind);

                    Assert.IsTrue(line.IsLine, where);
                    Assert.AreEqual(spec.Type, line.Type, where);
                    Assert.AreEqual(3, line.LocalPoints.Length, where);
                    Assert.AreEqual(spec.EntryRamp, line.LocalPoints[1].z, 0.01f, where + ": the ramp");
                    Assert.AreEqual(spec.EntryRamp + spec.Length, line.LocalPoints[2].z, 0.01f, where + ": the line");
                    Assert.AreEqual("Untagged", line.tag, where);
                    foreach (BoxCollider deck in line.DeckColliders) Assert.IsFalse(deck.enabled, where + ": closed decks");

                    // Pitched to the snow along the rail's heading
                    Vector3 f = line.transform.localRotation * Vector3.forward;
                    float expected = Mathf.Atan(Grade * f.z / new Vector2(f.x, f.z).magnitude) * Mathf.Rad2Deg;
                    Vector3 a = line.LocalPoints[1], b = line.LocalPoints[2];
                    float pitch = Mathf.Atan2(a.y - b.y, b.z - a.z) * Mathf.Rad2Deg;
                    Assert.AreEqual(expected, pitch, 0.5f, where + ": pitch");

                    // The rail's top stands its Top over the snow under the line's start
                    Vector3 start = line.transform.localPosition + line.transform.localRotation * a;
                    Assert.AreEqual(spec.Top, start.y - run.Chunk.SampleHeight(start.x, start.z), 0.12f, where + ": height");

                    // Drawn by its art, with no colliders in it
                    Transform art = line.transform.Find("RailArt");
                    Assert.IsNotNull(art, where);
                    Assert.AreEqual(0, art.GetComponentsInChildren<Collider>(true).Length, where + ": the art is drawn only");

                    // Its reservation covers the ramp start and the line end
                    ParkReservation reserved = reservations[run.ReservationsBefore + r];
                    Vector3 rampStart = line.transform.localPosition;
                    Vector3 end = line.transform.localPosition + line.transform.localRotation * b;
                    Assert.IsTrue(reserved.Contains(rampStart.x, rampStart.z), where + ": ramp start reserved");
                    Assert.IsTrue(reserved.Contains(end.x, end.z), where + ": line end reserved");

                    // No other rail of the chunk stands on its ground
                    for (int o = 0; o < rails.Count; o++)
                    {
                        if (o == r) continue;
                        Vector3 other = rails[o].transform.localPosition;
                        Assert.IsFalse(reserved.Contains(other.x, other.z), where + ": another rail starts on its ground");
                    }
                }
                built += rails.Count;
            }
            Assert.GreaterOrEqual(built, 5, "rails built over 40 seeds");
        }
    }
}
