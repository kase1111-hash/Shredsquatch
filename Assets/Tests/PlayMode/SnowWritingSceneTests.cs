using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The writing in the snow on a real chunk; the dog beside it, which comes by itself, woofs at whoever rides up and goes; and
    /// the dot on a tunnel's wall, which lights a name once it is touched.
    /// </summary>
    [TestFixture]
    public class SnowWritingSceneTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f, Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<WildlifeNews> _news = new List<WildlifeNews>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private WildlifeDirector _wildlife;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            CourseOrigin.Reset();
            _news.Clear();
            WildlifeEvents.Happened += Hear;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            WildlifeEvents.Happened -= Hear;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) Object.DestroyImmediate(chunk.gameObject);
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        private void Hear(WildlifeNews news) => _news.Add(news);

        private int Woofs()
        {
            int count = 0;
            foreach (WildlifeNews news in _news) if (news.Moment == WildlifeMoment.DogWoofed) count++;
            return count;
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private object Hidden(string name, params object[] with)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method.Invoke(_terrain, with);
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "TerrainGenerator." + field);
            f.SetValue(_terrain, value);
        }

        // A rider in a run, and the mountain with no chunk on it yet
        private IEnumerator Start(bool wildlife)
        {
            _rider = Make("Rider");
            _manager.SetPlayerReference(_rider.transform);
            if (wildlife)
            {
                _wildlife = Make("Wildlife").AddComponent<WildlifeDirector>();
                _wildlife.SetPlayer(_rider);
                _wildlife.Spawning = false;
            }
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
        }

        private IEnumerator Mountain()
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            Set("_chunkResolution", 65);
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            _terrain.SetSeed(Seed);
            yield return null;
        }

        private TerrainChunk Chunk(double x, double z)
        {
            var coord = new Vector2Int(Mathf.FloorToInt((float)(x / ChunkSize) + 0.5f), Mathf.FloorToInt((float)(z / ChunkSize) + 0.5f));
            Hidden("GenerateChunk", coord);
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                if (chunk.ChunkCoord == coord) return chunk;
            }
            Assert.Fail("no chunk " + coord);
            return null;
        }

        private static Transform Deep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        [UnityTest]
        public IEnumerator BothWritings_LieOnTheirChunk_CloseOverTheSnow_AndStopNobody()
        {
            yield return Start(false);
            yield return Mountain();
            var features = new TerrainFeatureSettings();
            foreach (SnowNote note in new[] { SnowNote.Thanks, SnowNote.Makers })
            {
                Assert.IsTrue(SnowWriting.TryGet(Seed, features, note, 0, out SnowWritingPlace place));
                TerrainChunk chunk = Chunk(place.X, place.Z);
                for (int i = 0; i < 3; i++) Hidden("SnowWriting_Continue");
                var box = new Bounds();
                int lines = 0, corners = 0;
                foreach (Transform writing in chunk.GetComponentsInChildren<Transform>(true))
                {
                    if (writing.name != "SnowWriting") continue;
                    Assert.IsEmpty(writing.GetComponentsInChildren<Collider>(), "nothing to run into");
                    Bounds line = writing.GetComponentInChildren<MeshRenderer>().bounds;
                    if (lines++ == 0) box = line;
                    else box.Encapsulate(line);
                    corners += writing.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount;
                }
                Assert.AreEqual(2, lines, note + ": a line a frame");
                Assert.AreEqual((float)place.X, box.center.x, 4f);
                Assert.AreEqual((float)place.Z, box.center.z, 4f);
                Assert.Greater(corners, 500);
                Assert.IsTrue(_terrain.TryGetGroundHeight(box.center.x, box.center.z, out float ground));
                Assert.That(ground, Is.InRange(box.min.y - 2f, box.max.y + 2f));
            }
        }

        [UnityTest]
        public IEnumerator TheDog_ComesByItself_WoofsOnce_TrotsOff_AndIsMetOnceARun()
        {
            yield return Start(true);
            yield return Mountain();
            _wildlife.SetTerrain(_terrain);
            Assert.IsTrue(SnowWriting.TryGet(Seed, _terrain.Features, SnowNote.Thanks, 0, out SnowWritingPlace place));
            foreach (TerrainChunk chunk in new[] { Chunk(place.X, place.Z), Chunk(place.X, place.Z - ChunkSize), Chunk(place.X - ChunkSize, place.Z), Chunk(place.X - ChunkSize, place.Z - ChunkSize) }) chunk.gameObject.layer = LayerMask.NameToLayer("Ground");
            Physics.SyncTransforms();

            Place((float)place.DogX, (float)place.DogZ - 130f);
            _wildlife.Spawning = true;
            for (int i = 0; i < 90 && _wildlife.Dogs.Dog == null; i++) yield return null;
            SnowDog dog = _wildlife.Dogs.Dog;
            Assert.IsNotNull(dog, "there it is");
            Assert.AreEqual(DogState.Waiting, dog.State);
            Assert.AreEqual((float)place.DogX, dog.transform.position.x, 0.1f);

            // Down to it at a rider's pace
            float woofedAt = 0f;
            for (int i = 0; i < 60 * 30 && dog.State != DogState.Gone; i++)
            {
                Place((float)place.DogX, _rider.transform.position.z + 12f * Frame);
                yield return null;
                if (woofedAt <= 0f && Woofs() > 0) woofedAt = Vector3.Distance(dog.transform.position, _rider.transform.position);
                if (dog.State == DogState.Leaving) Assert.Greater(place.DogSide * (dog.transform.position.x - (float)place.DogX), -0.5f, "away from the writing");
            }
            Assert.That(woofedAt, Is.InRange(8f, DogRules.WoofFurthest + 1f));
            Assert.AreEqual(DogState.Gone, dog.State, "and off it went");
            Assert.AreEqual(1, Woofs());

            // It does not come a second time in this run
            Place((float)place.DogX, (float)place.DogZ - 130f);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.IsNull(_wildlife.Dogs.Dog);
        }

        private void Place(float x, float z)
        {
            _terrain.TryGetGroundHeight(x, z, out float y);
            _rider.transform.position = new Vector3(x, y, z);
        }

        [UnityTest]
        public IEnumerator TheDog_IsBesideTheWritingThatTheRiderTurnsTo()
        {
            yield return Start(true);
            yield return Mountain();
            _wildlife.SetTerrain(_terrain);

            // Two writings that one rider is above
            SnowWritingPlace left = default, right = default;
            bool found = false;
            for (int seed = 1; seed < 80 && !found; seed++)
            {
                _terrain.SetSeed(seed);
                for (int column = -1; column <= 0 && !found; column++)
                {
                    found = SnowWriting.TryGet(seed, _terrain.Features, SnowNote.Thanks, column, out left) && SnowWriting.TryGet(seed, _terrain.Features, SnowNote.Thanks, column + 1, out right)
                        && right.X - left.X < 170 && System.Math.Abs(right.Z - left.Z) < 40;
                }
            }
            Assert.IsTrue(found, "no two of them near each other");
            int first = Mathf.RoundToInt((float)left.X / ChunkSize) - 1, last = Mathf.RoundToInt((float)right.X / ChunkSize) + 1;
            for (int x = first; x <= last; x++)
                for (int z = 7; z <= 8; z++) Chunk(x * ChunkSize, z * ChunkSize).gameObject.layer = LayerMask.NameToLayer("Ground");
            Physics.SyncTransforms();

            float above = (float)System.Math.Min(left.DogZ, right.DogZ) - 120f;
            Place((float)left.DogX, above);
            _wildlife.Spawning = true;
            for (int i = 0; i < 90 && _wildlife.Dogs.Dog == null; i++) yield return null;
            Assert.AreEqual((float)left.DogX, _wildlife.Dogs.Dog.transform.position.x, 0.5f);

            Place((float)right.DogX, above);
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual((float)right.DogX, _wildlife.Dogs.Dog.transform.position.x, 0.5f, "at the nearer one");
            Assert.AreEqual(0, Woofs());
            Assert.AreEqual(1, _wildlife.Dogs.ActiveCount);
        }

        /// <summary>Passed out of a woof's reach, the dog does not stay behind while the next writing is come to.</summary>
        [UnityTest]
        public IEnumerator TheDog_OfAWritingThatWasPassed_IsAtTheNext()
        {
            yield return Start(true);
            yield return Mountain();
            _wildlife.SetTerrain(_terrain);

            // One that lies further down than its neighbour, and near enough for the margin to hold the dog back
            SnowWritingPlace upper = default, lower = default;
            double below = 0;
            bool found = false;
            for (int seed = 1; seed < 400 && !found; seed++)
            {
                _terrain.SetSeed(seed);
                for (int column = -1; column <= 1 && !found; column++)
                {
                    if (!SnowWriting.TryGet(seed, _terrain.Features, SnowNote.Thanks, column, out SnowWritingPlace a) || !SnowWriting.TryGet(seed, _terrain.Features, SnowNote.Thanks, column + 1, out SnowWritingPlace b)) continue;
                    (upper, lower) = a.DogZ < b.DogZ ? (a, b) : (b, a);
                    below = upper.Z + SnowWriting.HalfLength(SnowNote.Thanks) + 2;
                    if (!upper.HasDog || !lower.HasDog || below > lower.Z - SnowWriting.HalfLength(SnowNote.Thanks)) continue;
                    double off = Away(in upper, below), next = Away(in lower, below);
                    found = next > DogRules.UnseenAt + 3 && off < next + DogRules.ChangesFor - 3
                        && lower.Near(Beside(in upper, in lower), below, DogRules.ComesBeside, DogRules.ComesAbove, 0);
                }
            }
            Assert.IsTrue(found, "no two of them like that");
            int first = Mathf.RoundToInt((float)System.Math.Min(upper.X, lower.X) / ChunkSize) - 1, last = Mathf.RoundToInt((float)System.Math.Max(upper.X, lower.X) / ChunkSize) + 1;
            for (int x = first; x <= last; x++)
                for (int z = 7; z <= 8; z++) Chunk(x * ChunkSize, z * ChunkSize).gameObject.layer = LayerMask.NameToLayer("Ground");
            Physics.SyncTransforms();

            float beside = (float)Beside(in upper, in lower);
            Place(beside, (float)upper.DogZ - 110f);
            _wildlife.Spawning = true;
            for (int i = 0; i < 90 && _wildlife.Dogs.Dog == null; i++) yield return null;
            Assert.AreEqual((float)upper.DogX, _wildlife.Dogs.Dog.transform.position.x, 0.5f, "at the one that is come to first");

            Place(beside, (float)below);
            for (int i = 0; i < 60; i++) yield return null;
            Assert.AreEqual(0, Woofs(), "out of its reach");
            Assert.AreEqual((float)lower.DogX, _wildlife.Dogs.Dog.transform.position.x, 0.5f, "at the next one");

            double Beside(in SnowWritingPlace from, in SnowWritingPlace to) => from.DogX + 40 * System.Math.Sign(to.DogX - from.DogX);
            double Away(in SnowWritingPlace place, double z) => System.Math.Sqrt(System.Math.Pow(place.DogX - Beside(in upper, in lower), 2) + System.Math.Pow(place.DogZ - z, 2));
        }

        [UnityTest]
        public IEnumerator ASnowball_IsAGameToTheDog()
        {
            yield return Start(true);
            _rider.transform.position = new Vector3(0f, 0f, -60f);
            SnowDog dog = _wildlife.Dogs.SpawnDog(Vector3.zero, 180f, 1);
            yield return null;
            int score = _manager.CurrentRun.TrickScore;
            var shot = new ShotInfo(AmmoKind.Snowball, new Vector3(0f, 0.5f, 0f), Vector3.back, Vector3.forward, 20f, Color.white, _rider.transform.position);
            Assert.IsTrue(dog.OnShot(shot));
            Assert.AreEqual(1, Woofs());
            Assert.AreEqual(DogState.Woofing, dog.State);
            dog.OnShot(shot);
            Assert.AreEqual(1, Woofs(), "it has said so");
            float highest = 0f;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                highest = Mathf.Max(highest, dog.transform.position.y);
            }
            Assert.Greater(highest, 0.08f, "a hop");
            Assert.AreEqual(DogState.Leaving, dog.State);
            Assert.Greater(dog.transform.position.x, 1f, "to its own side");
            Assert.AreEqual(score, _manager.CurrentRun.TrickScore, "and nothing is paid");

            _manager.StartRun(GameMode.Standard);
            yield return null;
            Assert.AreEqual(0, _wildlife.Dogs.ActiveCount, "a new run");
        }

        [UnityTest]
        public IEnumerator TheDot_LightsTheName_WhenItIsTouched()
        {
            Transform rider = Make("Rider").transform;
            rider.position = new Vector3(3f, 0f, -20f);
            SnowTunnelDotSpot spot = SnowTunnelDotSpot.Build(new Vector3(4f, -1.6f, 35f), () => rider, null);
            _made.Add(spot.gameObject);
            spot.transform.position = new Vector3(0f, 1f, 0f);
            Assert.IsEmpty(spot.GetComponentsInChildren<Collider>());

            for (int i = 0; i < 60; i++)
            {
                rider.position += Vector3.forward * (40f * Frame);
                yield return null;
            }
            Assert.IsFalse(spot.Lit, "three metres off is not a touch");
            Assert.AreEqual(0, spot.transform.childCount);

            // Fast, so that no frame finds the rider at it
            rider.position = new Vector3(0.6f, 0f, -20f);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                rider.position += Vector3.forward * 5f;
            }
            Assert.IsTrue(spot.Lit);
            Transform name = spot.transform.Find(SnowTunnelDotSpot.NameName);
            Assert.IsNotNull(name);
            Assert.AreEqual(new Vector3(4f, -0.6f, 35f), name.position);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.IsTrue(name.GetComponent<MeshRenderer>().enabled, "and stays lit");
        }

        /// <summary>One tunnel in eight runs down the border of two chunks.</summary>
        [UnityTest]
        public IEnumerator ATunnelOnABorder_HasOneDot()
        {
            yield return Start(false);
            yield return Mountain();
            SnowTunnel tunnel = default;
            bool found = false;
            for (int seed = 1; seed < 60 && !found; seed++)
            {
                _terrain.SetSeed(seed);
                found = SnowTunnelLayout.TryGet(seed, SnowTunnelPlace.Glacier, 0, 4, out tunnel);
            }
            Assert.IsTrue(found);
            Assert.IsTrue(SnowTunnelDot.TryGet(in tunnel, Art.SnowTunnelArt.LampFirst, Art.SnowTunnelArt.LampEvery, out SnowTunnelDot dot));
            Assert.AreEqual(384.0, tunnel.CentreX(dot.Z), 1e-9, "the border of two chunks");
            foreach (float x in new[] { 256f, 512f }) Chunk(x, dot.Z);
            for (int i = 0; i < 200; i++)
            {
                Hidden("SnowTunnels_Continue");
                if (i % 40 == 39) yield return null;
            }
            Assert.AreEqual(1, Object.FindObjectsByType<SnowTunnelDotSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator EveryGlacierTunnelsDot_IsOnItsWall()
        {
            yield return Start(false);
            yield return Mountain();
            SnowTunnel tunnel = default;
            bool found = false;
            // Not one on a chunk's border: the snow beside it is another chunk's
            for (int line = -6; line <= 6 && !found; line++) found = System.Math.Abs(line) != 4 && SnowTunnelLayout.TryGet(Seed, SnowTunnelPlace.Glacier, 0, line, out tunnel);
            Assert.IsTrue(found, "no tunnel to test on");
            Assert.IsTrue(SnowTunnelDot.TryGet(in tunnel, Art.SnowTunnelArt.LampFirst, Art.SnowTunnelArt.LampEvery, out SnowTunnelDot dot));
            double x = tunnel.CentreX(dot.Z);
            TerrainChunk chunk = Chunk(x, dot.Z);
            for (int i = 0; i < 400 && Deep(chunk.transform, SnowTunnelDotSpot.DotName) == null; i++)
            {
                Hidden("SnowTunnels_Continue");
                if (i % 40 == 39) yield return null;
            }
            Transform spot = Deep(chunk.transform, SnowTunnelDotSpot.DotName);
            Assert.IsNotNull(spot, "no dot");
            Assert.AreEqual((float)dot.Z, spot.position.z, 0.5f);
            Assert.AreEqual(dot.Side == 1 ? 1f : -1f, Mathf.Sign(spot.position.x - (float)x));
            Assert.IsTrue(_terrain.TryGetGroundHeight((float)x, (float)dot.Z, out float floor));
            Assert.That(spot.position.y - floor, Is.InRange(0.6f, 3.2f));
        }
    }
}
