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
    /// The writing in the snow below a lodge, on a real chunk; the dog beside it, which comes by itself, woofs at whoever rides up and
    /// goes, or runs along with a rider who was asked to look out for it; and the dot on a tunnel's wall, which lights a name once it is touched.
    /// </summary>
    [TestFixture]
    public class SnowWritingSceneTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f, Frame = 1f / 60f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<WildlifeNews> _news = new List<WildlifeNews>();
        private float _savedCaptureDeltaTime;
        private const string ProgressKey = "PlayerProgress";
        private string _savedProgress;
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
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            _manager = Make("GameManager").AddComponent<GameManager>();
            _manager.Progress.DogStory = DogStorySteps.Unheard;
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
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            PlayerPrefs.Save();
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

        private static int Written(TerrainChunk chunk)
        {
            int count = 0;
            foreach (Transform t in chunk.GetComponentsInChildren<Transform>(true)) if (t.name == "SnowWriting") count++;
            return count;
        }

        [UnityTest]
        public IEnumerator BothWritings_LieOnTheirChunk_CloseOverTheSnow_AndStopNobody()
        {
            yield return Start(false);
            yield return Mountain();
            var features = new TerrainFeatureSettings();
            foreach (SnowNote note in new[] { SnowNote.Thanks, SnowNote.Makers })
            {
                Assert.IsTrue(SnowWriting.TryGet(Seed, features, note, 0, 0, out SnowWritingPlace place));
                TerrainChunk chunk = Chunk(place.X, place.Z);
                int before = Written(chunk);
                for (int i = 1; i <= 4; i++)
                {
                    Hidden("SnowWriting_Continue");
                    Assert.LessOrEqual(Written(chunk), before + i, "a line a frame");
                }
                var box = new Bounds();
                int lines = 0, corners = 0;
                foreach (Transform writing in chunk.GetComponentsInChildren<Transform>(true))
                {
                    if (writing.name != "SnowWriting") continue;
                    Assert.IsEmpty(writing.GetComponentsInChildren<Collider>(), "nothing to run into");
                    Bounds line = writing.GetComponentInChildren<MeshRenderer>().bounds;
                    // The two may share a chunk, one some way below the other
                    if (Mathf.Abs(line.center.z - (float)place.Z) > 30f) continue;
                    if (lines++ == 0) box = line;
                    else box.Encapsulate(line);
                    corners += writing.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount;
                }
                Assert.AreEqual(2, lines, note + ": both its lines");
                // The dog's share of the first one lies to one side of it, and above
                Assert.AreEqual((float)place.X, box.center.x, 5f);
                Assert.AreEqual((float)place.Z, box.center.z, 5f);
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
            SnowWritingPlace place = Lodge(0);

            yield return UntilItWaits(place);
            SnowDog dog = _wildlife.Dogs.Dog;

            // Down to it at a rider's pace
            float woofedAt = 0f;
            for (int i = 0; i < 60 * 30 && dog.State != DogState.Gone; i++)
            {
                Place((float)place.DogX, _rider.transform.position.z + 12f * Frame);
                yield return null;
                if (woofedAt <= 0f && Woofs() > 0) woofedAt = Vector3.Distance(dog.transform.position, _rider.transform.position);
                Assert.AreNotEqual(DogState.Running, dog.State, "nobody has asked after it");
                if (dog.State == DogState.Leaving) Assert.Greater(place.DogSide * (dog.transform.position.x - (float)place.DogX), -0.5f, "away from the writing");
            }
            Assert.That(woofedAt, Is.InRange(8f, DogRules.WoofFurthest + 1f));
            Assert.AreEqual(DogState.Gone, dog.State, "and off it went");
            Assert.AreEqual(1, Woofs());
            Assert.AreEqual(DogStorySteps.Unheard, _manager.Progress.DogStory, "that was nobody's dog yet");

            // It does not come a second time in this run
            Place((float)place.DogX, (float)place.DogZ - 130f);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.IsNull(_wildlife.Dogs.Dog);

            // But there is one below the next lodge, and here as well once Chris has asked after it
            yield return UntilItWaits(Lodge(1));
            Place((float)place.DogX, (float)place.DogZ - 500f);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsNull(_wildlife.Dogs.Dog, "left far behind");
            Assert.IsTrue(_manager.TellDogStory(DogStorySteps.Told));
            yield return UntilItWaits(place);
        }

        // A lodge's lower end on the snow, and the writing with the dog there
        private SnowWritingPlace Lodge(int lane)
        {
            Assert.IsTrue(SnowWriting.TryGet(Seed, _terrain.Features, SnowNote.Thanks, 0, lane, out SnowWritingPlace place));
            for (int z = -1; z <= 1; z++) Chunk(place.X, place.Z + z * ChunkSize).gameObject.layer = LayerMask.NameToLayer("Ground");
            Physics.SyncTransforms();
            return place;
        }

        private IEnumerator UntilItWaits(SnowWritingPlace place)
        {
            Place((float)place.DogX, (float)place.DogZ - 130f);
            _wildlife.Spawning = true;
            for (int i = 0; i < 90 && _wildlife.Dogs.Dog == null; i++) yield return null;
            SnowDog dog = _wildlife.Dogs.Dog;
            Assert.IsNotNull(dog, "there it is");
            Assert.AreEqual(DogState.Waiting, dog.State);
            Assert.AreEqual((float)place.DogX, dog.transform.position.x, 0.1f);
            Assert.AreEqual((float)place.DogZ, dog.transform.position.z, 0.1f);
        }

        /// <summary>Who has heard Chris in the lodge finds it: that is told once, and it runs along for a little, barking, beside the board and never under it.</summary>
        [UnityTest]
        public IEnumerator TheDog_ThatIsAskedAfter_IsFound_AndRunsAlong()
        {
            yield return Start(true);
            yield return Mountain();
            _wildlife.SetTerrain(_terrain);
            SnowWritingPlace place = Lodge(0);
            Assert.IsTrue(_manager.TellDogStory(DogStorySteps.Told));
            int found = 0;
            _manager.OnDogStory += step => { if (step == DogStorySteps.Found) found++; };

            yield return UntilItWaits(place);
            SnowDog dog = _wildlife.Dogs.Dog;
            float x = (float)place.DogX - place.DogSide * 2f, ran = 0f, nearest = 99f, beside = 0f;
            for (int i = 0; i < 60 * 40 && dog.State != DogState.Gone; i++)
            {
                Place(x, _rider.transform.position.z + 11f * Frame);
                yield return null;
                Assert.AreEqual(Woofs() > 0 ? DogStorySteps.Found : DogStorySteps.Told, _manager.Progress.DogStory, "found by its woof");
                if (dog.State != DogState.Running) continue;
                ran += Frame;
                Vector3 off = dog.transform.position - _rider.transform.position;
                off.y = 0f;
                nearest = Mathf.Min(nearest, off.magnitude);
                if (off.magnitude < 5f) beside += Frame;
            }
            Assert.AreEqual(1, found, "told once");
            Assert.AreEqual(DogRules.RunSeconds, ran, 0.2f);
            Assert.Greater(beside, 2.5f, "it keeps them company");
            Assert.Greater(nearest, 1.2f, "and never under the board");
            Assert.That(Woofs(), Is.InRange(4, 9), "barking");
            Assert.AreEqual(DogState.Gone, dog.State, "then it is on its way");
        }

        [UnityTest]
        public IEnumerator TheDog_IsNotFoundWithASledInTow()
        {
            yield return Start(true);
            _manager.TellDogStory(DogStorySteps.Told);
            _manager.CurrentRun.Towing = true;
            _rider.transform.position = new Vector3(0f, 0f, -8f);
            SnowDog dog = _wildlife.Dogs.SpawnDog(Vector3.zero, 180f, 1);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(1, Woofs());
            Assert.AreEqual(DogState.Leaving, dog.State, "it is met as ever");
            Assert.AreEqual(DogStorySteps.Told, _manager.Progress.DogStory, "and is still to be found");

            _manager.CurrentRun.Towing = false;
            dog = _wildlife.Dogs.SpawnDog(Vector3.zero, 180f, 1);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(DogStorySteps.Found, _manager.Progress.DogStory);
            Assert.AreEqual(DogState.Running, dog.State, "about a rider who stands there");
            Assert.Greater(Vector3.Distance(dog.transform.position, _rider.transform.position), 1.2f);
        }

        private void Place(float x, float z)
        {
            _terrain.TryGetGroundHeight(x, z, out float y);
            _rider.transform.position = new Vector3(x, y, z);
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
