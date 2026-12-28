using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;
using Object = UnityEngine.Object;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A sleigh ride and a dogsled on a groomed run's real chunks: each comes out ahead of the rider, stands on the snow with nothing
    /// solid on it, sets out, leaves its runners' marks, pays once for a close pass, goes with the world when that moves, and is
    /// gone with the run; and a team without anybody's ride round it. The rider is a bare object the test moves.
    /// </summary>
    [TestFixture]
    public class SleighTests
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private HashSet<GameObject> _before;
        private GameManager _game;
        private TerrainGenerator _terrain;
        private SleighDirector _sleighs;
        private SnowTrackSystem _tracks;
        private Transform _player;
        private SleighRide _ride;
        private float _savedCaptureDeltaTime;

        [SetUp]
        public void SetUp()
        {
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.DestroyImmediate(root);
            }
            CourseOrigin.Reset();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
        }

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        // A run with the upper part of the slope's first ride of that kind loaded, and the rider a little above it
        private IEnumerator Begin(GameMode mode = GameMode.Standard, bool dogs = false)
        {
            _game = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;
            Assert.IsTrue(FirstRide(dogs, out _ride));

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            double x = _ride.Way.X(_ride.StartZ);
            for (int cz = Mathf.RoundToInt((float)(_ride.StartZ - 200) / ChunkSize); cz <= Mathf.RoundToInt((float)(_ride.StartZ + 200) / ChunkSize); cz++)
            {
                for (int cx = Mathf.RoundToInt((float)(x - 30) / ChunkSize); cx <= Mathf.RoundToInt((float)(x + 30) / ChunkSize); cx++)
                {
                    generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
                }
            }
            yield return null;
            Physics.SyncTransforms();

            _player = new GameObject("Player").transform;
            _game.SetPlayerReference(_player);
            _tracks = new GameObject("Tracks").AddComponent<SnowTrackSystem>();
            _tracks.SetTerrain(_terrain);
            _sleighs = new GameObject("Sleighs").AddComponent<SleighDirector>();
            _sleighs.SetPlayer(_player.gameObject);
            _sleighs.SetTerrain(_terrain);
            yield return null;
            Assert.IsNull(_sleighs.Outfit, "nobody before a run");

            _game.StartRun(mode, Difficulty.Easy);
            yield return null;
            Stand(0, _ride.StartZ - 160);
            // It is got ready a piece a frame
            yield return Wait(40);
        }

        private bool FirstRide(bool dogs, out SleighRide ride)
        {
            for (double z = 0; z < 26000; z += 100)
            {
                if (!SleighLayout.TryNext(Seed, _terrain.Features, 0, z, 150, 430, 200, out ride) || ride.Santa || ride.Dogs != dogs) continue;
                // Set out for from 160 m above it, it has to be the first one there as well
                double x = ride.Way.X(ride.StartZ - 160);
                if (SleighLayout.TryNext(Seed, _terrain.Features, x, ride.StartZ - 160, 150, 430, SleighDirector.Aside, out SleighRide first) && first.Key == ride.Key) return true;
            }
            ride = default;
            return false;
        }

        // aside: to the side of the ride's own line
        private void Stand(double aside, double z)
        {
            double x = _ride.Way.X(z) + aside;
            float wz = CourseOrigin.WorldZ(z);
            _player.position = new Vector3((float)x, _terrain.TryGetSurfaceHeight((float)x, wz, out float y) ? y : 0f, wz);
        }

        private static IEnumerator Wait(int frames)
        {
            for (int i = 0; i < frames; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator ARide_ComesOut_OnTheSnow_GoesDownIt_AndIsGoneWithTheRun() => ComesAndGoes(false);

        [UnityTest]
        public IEnumerator ADogsled_ComesOut_OnTheSnow_GoesDownIt_AndIsGoneWithTheRun() => ComesAndGoes(true);

        private IEnumerator ComesAndGoes(bool dogs)
        {
            yield return Begin(dogs: dogs);
            SleighOutfit outfit = _sleighs.Outfit;
            Assert.IsNotNull(outfit);
            Assert.AreEqual(dogs, outfit is DogSledOutfit);
            Assert.AreEqual(_ride.Key, _sleighs.Drive.Ride.Key);
            Assert.IsTrue(outfit.IsShown);
            foreach (Collider collider in outfit.GetComponentsInChildren<Collider>(true)) Assert.IsTrue(collider.isTrigger, "nothing to stand against");
            Assert.AreEqual(0, outfit.GetComponentsInChildren<Rigidbody>(true).Length);
            foreach (Renderer renderer in outfit.GetComponentsInChildren<Renderer>()) Assert.AreEqual(1, renderer.sharedMaterials.Length, "one draw each");

            double from = _sleighs.Drive.Z;
            yield return Wait(300);
            Assert.Greater(_sleighs.Drive.Z, from + 5, "under way");
            Vector3 at = outfit.transform.position;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
            Assert.AreEqual(snow, at.y, 0.05f);
            Assert.Greater(_tracks.CountOf(TrackKind.Runners), 0, "marks behind it");

            _game.ReturnToMenu();
            yield return Wait(3);
            Assert.IsNull(_sleighs.Outfit);
            Assert.IsFalse(outfit.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AClosePass_PaysOnce() => PaysOnce(false);

        [UnityTest]
        public IEnumerator AClosePassOfADogsled_PaysOnce() => PaysOnce(true);

        private IEnumerator PaysOnce(bool dogs)
        {
            yield return Begin(dogs: dogs);
            for (int ride = 0; ride < 2; ride++)
            {
                double z = _sleighs.Drive.Z - 20;
                while (z < _sleighs.Drive.FrontZ + 6)
                {
                    z += 0.4;
                    Stand(-2.4, z);
                    yield return null;
                }
                Stand(-2.4, _sleighs.Drive.Z - 80);
                yield return Wait(3);
            }
            Assert.AreEqual(1, _game.CurrentRun.TimesFrom(ScoreSource.SleighPass));
            Assert.AreEqual(SleighRules.PassPoints, _game.CurrentRun.PointsFrom(ScoreSource.SleighPass));
        }

        [UnityTest]
        public IEnumerator WhenTheWorldMoves_ItGoesWithIt()
        {
            yield return Begin();
            Vector3 at = _sleighs.Outfit.transform.position;
            var delta = new Vector3(0f, 500f, -12288f);
            CourseOrigin.Shift(12288.0, -500.0);
            Assert.Less((at + delta - _sleighs.Outfit.transform.position).magnitude, 0.05f);
        }

        [UnityTest]
        public IEnumerator ADogsledsWay_IsMarked_WithNothingSolid_AndTheMarkersGoWithTheWorld_AndWithTheRun()
        {
            yield return Begin(dogs: true);
            DogTeamMarkers markers = _sleighs.GetComponentInChildren<DogTeamMarkers>();
            Assert.IsNotNull(markers);
            Assert.IsTrue(markers.IsOn);
            Assert.Greater(markers.Standing, 6);
            Assert.AreEqual(0, markers.GetComponentsInChildren<Collider>(true).Length, "pictures, not walls");
            var drawn = markers.GetComponent<MeshRenderer>();
            Assert.IsTrue(drawn.enabled);
            Assert.AreEqual(1, drawn.sharedMaterials.Length);

            // Every wand's foot is in the snow beside the way
            var vertices = new List<Vector3>();
            markers.GetComponent<MeshFilter>().sharedMesh.GetVertices(vertices);
            Vector3 origin = markers.transform.position;
            foreach (Vector3 v in vertices)
            {
                if (v == Vector3.zero) continue;
                Vector3 at = origin + v;
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
                Assert.That(at.y - snow, Is.InRange(-0.6f, 1.6f));
                Assert.That(Mathf.Abs(at.x - (float)_ride.Way.X(CourseOrigin.CourseZ(at.z))), Is.InRange(1.8f, 4.2f), "in the way of the team");
            }

            var delta = new Vector3(0f, 500f, -12288f);
            CourseOrigin.Shift(12288.0, -500.0);
            Assert.Less((origin + delta - markers.transform.position).magnitude, 0.05f);

            _game.ReturnToMenu();
            yield return Wait(3);
            Assert.IsFalse(markers.IsOn);
            Assert.IsFalse(drawn.enabled);
        }

        [UnityTest]
        public IEnumerator ATeamOfItsOwn_FollowsWhoeverSteers_AndStretchesOutInTheAir()
        {
            yield return Begin();
            var bodies = new DogTeamBodies();
            var root = new GameObject("A sled of our own");
            Material material = LightShowBodies.MaterialOf(_terrain.PlainMaterial);
            var look = new DogTeamLook { Dogs = 6, Colour = ShowPaint.Blue, OwnLeader = true, Leader = DogCoat.Sandy };
            DogTeam team = DogTeam.Create(root.transform, bodies, look, material, false);
            DogSledBody sled = DogSledBody.Create(team.transform, bodies, look.Colour, false, material, false);
            Assert.IsTrue(sled.StepOn(1, null));
            Assert.IsTrue(sled.HasMusher);
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider>(true).Length);
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>()) Assert.AreEqual(1, renderer.sharedMaterials.Length, "one draw each");

            var trail = new DogBendTrail(_terrain);
            Vector3 at = Snow(new Vector3((float)_ride.Way.X(_ride.StartZ - 40), 0f, CourseOrigin.WorldZ(_ride.StartZ - 40)));
            trail.Put(at, 0f);
            float yaw = 0f;
            for (int i = 0; i < 90; i++)
            {
                yaw += 0.4f / 60f;
                at = Snow(at + new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw)) * (8f / 60f));
                trail.Follow(1f / 60f, at, yaw, 8f);
                Assert.IsTrue(team.Step(1f / 60f, 8f, trail));
                sled.Stand(team.SledFrame);
                yield return null;
            }
            Assert.IsTrue(team.IsShown);
            Assert.Less((team.transform.position - at).magnitude, 0.01f, "under the sled");
            Assert.AreEqual(yaw, team.Yaw, 0.01f);
            Assert.Greater(team.RowFrame(2).Yaw, yaw + 0.1f, "the leaders are round the bend first");
            Assert.Greater(team.TurnRate, 0.2f);

            // Off a lip, rising
            team.Airborne = true;
            trail.Fly(1f / 60f, at + Vector3.up * 2f, yaw, 0.1f);
            Assert.IsTrue(team.Step(1f / 60f, 8f, trail));
            Assert.AreEqual(at.y + 2f, team.transform.position.y, 0.01f);
            Assert.Greater(team.SledFrame.Forward.Y, 0.05f);
            bodies.Clear();
        }

        private Vector3 Snow(Vector3 at)
        {
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out at.y));
            return at;
        }

        [UnityTest]
        public IEnumerator InAnAvalanche_NobodyGoesForARide()
        {
            yield return Begin(GameMode.Avalanche);
            yield return Wait(60);
            Assert.IsNull(_sleighs.Outfit);
        }

        [UnityTest]
        public IEnumerator InADogsledRace_TheRunsAreTheRacersOwn()
        {
            yield return Begin(GameMode.DogSled, true);
            yield return Wait(60);
            Assert.IsNull(_sleighs.Outfit);
            Assert.IsNull(_sleighs.GetComponentInChildren<DogTeamMarkers>());
        }
    }
}
