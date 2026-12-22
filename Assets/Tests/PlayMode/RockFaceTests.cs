using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The rock faces on real chunks: a cap to ride on, rock to crash into, and an edge that throws a
    /// rolling board into the air at once. A bare rider (no jump controller, so the lip's launch zone does
    /// nothing) and a generator that builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class RockFaceTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _manager = Make("GameManager").AddComponent<GameManager>();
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

        private static DropFeature FirstDrop(bool cliff)
        {
            var found = new List<DropFeature>();
            CliffStep.InRect(Seed, new TerrainFeatureSettings(), -900, 2000, 900, 6000, found);
            foreach (DropFeature d in found)
            {
                // Its lane in the middle of a chunk's width, so one column of chunks holds the ride
                double across = System.Math.Abs(d.LipX - System.Math.Round(d.LipX / ChunkSize) * ChunkSize);
                if (d.IsCliff == cliff && across < 60) return d;
            }
            Assert.Fail("no " + (cliff ? "cliff" : "drop") + " to test on");
            return default;
        }

        // The generator with the chunks round the lip built, and the lip's face finished
        private IEnumerator Build(DropFeature d)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("RockFaces_Continue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(carryOn, "TerrainGenerator.RockFaces_Continue");

            int cx = Mathf.RoundToInt((float)d.LipX / ChunkSize);
            int first = Mathf.RoundToInt(((float)d.LipZ - 40f) / ChunkSize), last = Mathf.RoundToInt(((float)d.LipZ + 60f) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });

            // Three steps a face, one a frame
            for (int i = 0; i < 12; i++)
            {
                carryOn.Invoke(_terrain, null);
                yield return null;
            }
            Physics.SyncTransforms();
        }

        private static RaycastHit Down(DropFeature d, float u)
        {
            var from = new Vector3((float)d.LipX, 0f, (float)d.LipZ + u);
            from.y = 5000f;
            Assert.IsTrue(Physics.Raycast(from, Vector3.down, out RaycastHit hit, 20000f, ~0,
                QueryTriggerInteraction.Ignore), "nothing under the lane at u " + u);
            return hit;
        }

        // How far past the lip row the cap's solid edge stands, in the middle of the lane
        private static float EdgeOf(DropFeature d)
        {
            float edge = 0f;
            for (float u = 2f; u < 10f; u += 0.05f)
            {
                if (Down(d, u).collider.name == RockFaceBuilder.CapName) edge = u;
            }
            return edge;
        }

        [UnityTest]
        public IEnumerator Cliff_HasACapToRide_ASquareEdge_AndRockToHit()
        {
            DropFeature d = FirstDrop(true);
            yield return Build(d);

            RaycastHit cap = Down(d, 3f);
            Assert.AreEqual(RockFaceBuilder.CapName, cap.collider.name, "the cap carries the table over the step");
            Assert.AreEqual("Untagged", cap.collider.tag, "riding on it is not a crash");
            Assert.AreEqual(LayerMask.NameToLayer("Ground"), cap.collider.gameObject.layer);
            Assert.Greater(cap.normal.y, 0.8f);

            float edge = EdgeOf(d);
            Assert.That(edge, Is.InRange(4.3f, 7.5f), "it ends in front of the whole step");
            RaycastHit below = Down(d, edge + 4f);
            Assert.Greater(Down(d, edge - 0.1f).point.y - below.point.y, 0.7f * (float)d.Height, "and the ground is far below it");

            // Coming back up the slope into the face, halfway up it
            var from = new Vector3((float)d.LipX, 0f, (float)d.LipZ + edge + 12f);
            from.y = Mathf.Lerp(Down(d, edge + 4f).point.y, cap.point.y, 0.5f);
            Assert.IsTrue(Physics.Raycast(from, Vector3.back, out RaycastHit rock, 20f, ~0, QueryTriggerInteraction.Ignore));
            Assert.AreEqual(RockFaceBuilder.SolidName, rock.collider.name);
            Assert.IsTrue(rock.collider.CompareTag("Rock"));
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), rock.collider.gameObject.layer);
            Assert.Less(Mathf.Abs(rock.normal.y), 0.75f, "a wall");

            // Drawn, and gone with its chunk
            RockFaceBuilder face = rock.collider.GetComponentInParent<RockFaceBuilder>();
            Assert.IsNotNull(face);
            Assert.That(face.GetComponentsInChildren<MeshRenderer>(true).Length, Is.InRange(2, 3), "rock, dark rock and snow");
            Mesh solid = ((MeshCollider)rock.collider).sharedMesh;
            Object.Destroy(face.GetComponentInParent<TerrainChunk>().gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(face == null, "the face goes with its chunk");
            Assert.IsTrue(solid == null, "and so does its collider's mesh");
        }

        [UnityTest]
        public IEnumerator RollingOff_IsInTheAirAtTheEdge([Values(false, true)] bool cliff, [Values(40f, 120f)] float kmh)
        {
            DropFeature d = FirstDrop(cliff);
            yield return Build(d);
            float edge = EdgeOf(d);

            GameObject rider = Make("Rider");
            rider.SetActive(false);
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.SetActive(true);
            yield return null;

            _manager.StartRun(GameMode.Standard);
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(Down(d, -6f).point + Vector3.up * 0.1f, Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            physics.SetSpeedAfterRecovery(kmh);

            bool rode = false;
            float left = float.NaN;
            for (int i = 0; i < 180 && float.IsNaN(left); i++)
            {
                yield return null;
                float u = rider.transform.position.z - (float)d.LipZ;
                if (physics.IsGrounded) rode = true;
                else if (rode) left = u;
            }
            Assert.IsTrue(rode, "it rode the table");
            Assert.That(left - edge, Is.InRange(-1f, 1f + kmh / 3.6f / 60f), "in the air within a metre (and the frame that carried it there) of the edge");

            // Still flying a third of a second on: it is not held to the face
            for (int i = 0; i < 12; i++)
            {
                yield return null;
                Assert.IsFalse(physics.IsGrounded, "it caught the face");
            }
        }
    }
}
