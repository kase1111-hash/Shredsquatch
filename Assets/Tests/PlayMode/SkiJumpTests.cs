using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A ski jump on real chunks: the table is ridden and throws the rider, who lands on the hill; its rails let nobody through and
    /// hurt nobody; and the board tells of the jump. The generator builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class SkiJumpTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private SkiJumpPlace _place;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            CourseOrigin.Reset();
            _manager = Make("GameManager").AddComponent<GameManager>();
            _place = SkiJumpLayout.At(Seed, 0, 0);
        }

        [TearDown]
        public override void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static MethodInfo Private(string name, params System.Type[] arguments)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        // The chunks of the jump, from its gate to its board, dressed to the last step
        private IEnumerator Build()
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            int column = Mathf.RoundToInt((float)_place.X / ChunkSize);
            int first = Mathf.RoundToInt((float)_place.GateZ / ChunkSize), last = Mathf.RoundToInt((float)_place.BoardZ / ChunkSize);
            MethodInfo generate = Private("GenerateChunk", typeof(Vector2Int));
            for (int row = first; row <= last; row++) generate.Invoke(_terrain, new object[] { new Vector2Int(column, row) });
            MethodInfo faces = Private("RockFaces_Continue"), carryOn = Private("Cliffs_Continue");
            for (int i = 0; i < 60; i++)
            {
                faces.Invoke(_terrain, null);
                carryOn.Invoke(_terrain, null);
                if (i % 10 == 0) yield return null;
            }
            Physics.SyncTransforms();
            yield return null;
        }

        private static RaycastHit Down(double x, double z)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 20000f, ~0, QueryTriggerInteraction.Ignore),
                "nothing under x " + x + " z " + z);
            return hit;
        }

        private SnowboardPhysics MakeRider(double z, float kmh, out CharacterController controller)
        {
            GameObject rider = Make("Rider");
            rider.SetActive(false);
            controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.transform.SetPositionAndRotation(Down(_place.X, z).point + Vector3.up * 0.1f, Quaternion.identity);
            rider.SetActive(true);
            _manager.StartRun(GameMode.Standard);
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(Down(_place.X, z).point + Vector3.up * 0.1f, Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            physics.SetSpeedAfterRecovery(kmh);
            return physics;
        }

        [UnityTest]
        public IEnumerator TheTable_IsADeckWithATakeOff_AndItsWallsAreSoft()
        {
            yield return Build();

            RaycastHit deck = Down(_place.X, _place.LipZ - 2);
            Assert.AreEqual(SkiJumpBodies.DeckName, deck.collider.name);
            Assert.AreEqual(ParkFeatureBuilder.GroundLayer, deck.collider.gameObject.layer);
            Assert.IsTrue(deck.collider.CompareTag("Untagged"));
            Assert.IsNotNull(deck.collider.GetComponentInParent<SignedDeck>());
            Assert.IsNotNull(RoofDeck.Of(deck.collider));

            RampZone zone = null;
            foreach (RampZone z in Object.FindObjectsByType<RampZone>(FindObjectsSortMode.None))
            {
                if (z.transform.parent != null && z.transform.parent.name == SkiJumpBodies.ZoneName) zone = z;
            }
            Assert.IsNotNull(zone);
            Assert.IsTrue(zone.Takeoff);
            Assert.AreEqual((float)_place.LipZ, zone.transform.TransformPoint(0f, 0f, zone.LipLocalZ).z, 0.02f, "it ends on the edge");
            Bounds box = zone.GetComponent<BoxCollider>().bounds;
            foreach (double back in new[] { 1.0, 6, 11, 17 })
            {
                Assert.IsTrue(box.Contains(Down(_place.X, _place.LipZ - back).point + Vector3.up), "a rider " + back + " m above the edge is in it");
            }

            Transform walls = null;
            foreach (SoftWall wall in Object.FindObjectsByType<SoftWall>(FindObjectsSortMode.None)) if (wall.name == SkiJumpBodies.WallsName) walls = wall.transform;
            Assert.IsNotNull(walls);
            Assert.IsTrue(walls.CompareTag("Untagged"));
            Assert.Greater(SkiJumpBoard.Count, 0, "the board's lamps");
        }

        [UnityTest]
        public IEnumerator RollingOverTheTable_LandsOnTheHill_InTheMiddle([Values(60f, 110f)] float kmh)
        {
            yield return Build();
            SnowboardPhysics physics = MakeRider(_place.LipZ - 40, kmh, out _);

            bool rode = false, flew = false;
            float landed = float.NaN;
            for (int i = 0; i < 600 && float.IsNaN(landed); i++)
            {
                yield return null;
                float past = physics.transform.position.z - (float)_place.LipZ;
                if (past < 0f && past > -6f && physics.IsGrounded) rode = true;
                if (!physics.IsGrounded && past > 4f) flew = true;
                else if (flew && physics.IsGrounded) landed = past;
            }
            Assert.IsTrue(rode, "over the table on the board");
            Assert.IsTrue(flew, "thrown off its edge");
            Assert.That(landed, Is.InRange(15f, 90f));
            Assert.Less(Mathf.Abs(physics.transform.position.x - (float)_place.X), 6f);
        }

        [UnityTest]
        public IEnumerator TheTracks_BringASlowBoardUpToAJumpersSpeed_AndItFliesFar()
        {
            yield return Build();
            SnowboardPhysics physics = MakeRider(_place.GateZ + 4, 50f, out _);
            var director = Make("SkiJumpDirector").AddComponent<SkiJumpDirector>();
            director.SetTerrain(_terrain);
            director.SetPlayer(physics.gameObject);

            float atEdge = 0f, landed = float.NaN;
            bool flew = false;
            for (int i = 0; i < 1200 && float.IsNaN(landed); i++)
            {
                yield return null;
                float past = physics.transform.position.z - (float)_place.LipZ;
                if (past < 0f)
                {
                    atEdge = physics.CurrentSpeedKmh;
                    Assert.Less(Mathf.Abs(physics.transform.position.x - (float)_place.X), 1f, "it keeps to them");
                }
                if (!physics.IsGrounded && past > 4f) flew = true;
                else if (flew && physics.IsGrounded) landed = past;
            }
            Assert.That(atEdge, Is.InRange(105f, 125f));
            Assert.Greater(landed, 50f, "without so much as a jump at the edge");
        }

        [UnityTest]
        public IEnumerator TheRails_KeepTheRiderOnTheTable_AndCostNothing()
        {
            yield return Build();
            SnowboardPhysics physics = MakeRider(_place.LipZ - 28, 70f, out _);
            physics.transform.rotation = Quaternion.Euler(0f, 20f, 0f);

            float least = float.MaxValue;
            for (int i = 0; i < 240 && physics.transform.position.z < _place.LipZ; i++)
            {
                yield return null;
                least = Mathf.Min(least, physics.CurrentSpeed);
                Assert.Less(Mathf.Abs(physics.transform.position.x - (float)_place.X), SkiJumpSite.RailAcross + 0.5, "not through the rail");
            }
            Assert.GreaterOrEqual(physics.transform.position.z, (float)_place.LipZ, "over the edge, not stuck against a rail");
            Assert.Greater(least, 40f / 3.6f);
        }

        [UnityTest]
        public IEnumerator TheBoard_FollowsAJump_AndHoldsWhatItPaid()
        {
            yield return Build();
            var director = Make("SkiJumpDirector").AddComponent<SkiJumpDirector>();
            director.SetTerrain(_terrain);
            GameObject rider = Make("Rider");
            director.SetPlayer(rider);
            yield return null;
            Assert.AreEqual(SkiJumpState.Idle, director.Log.State);

            for (double m = -6; m < 60; m += 0.75)
            {
                rider.transform.position = new Vector3((float)_place.X, 0f, (float)(_place.LipZ + m));
                yield return null;
            }
            Assert.AreEqual(SkiJumpState.Flying, director.Log.State);
            Assert.AreEqual(59, director.Log.Metres, 1);

            Assert.IsTrue(director.Log.Land(_place.LipZ + 60, new LastTrick { Serial = 1, Kind = LastTrickKind.Air, Name = "360", Points = 4200, Multiplier = 1f }));
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(SkiJumpState.Landed, director.Log.State);
            Assert.AreEqual(4200, director.Log.BestPoints);

            // The board's pictures go with the last chunk that has one
            var board = Object.FindAnyObjectByType<SkiJumpBoard>();
            Assert.IsNotNull(board);
            Material material = board.GetComponentInChildren<MeshRenderer>().sharedMaterial;
            foreach (SkiJumpBoard b in Object.FindObjectsByType<SkiJumpBoard>(FindObjectsSortMode.None)) Object.Destroy(b.gameObject);
            yield return null;
            yield return null;
            Assert.AreEqual(0, SkiJumpBoard.Count);
            Assert.IsTrue(material == null);
        }
    }
}
