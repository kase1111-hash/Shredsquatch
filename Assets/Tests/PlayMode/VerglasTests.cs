using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The clear ice on a slab (CragSlabArt.IceFrom to IceTo), ridden: a board has no grip on it and all of it before and after, and rolls on and off it at any
    /// speed without a bump, a drop or a fall. A generator that builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class VerglasTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private Transform _rider;
        private bool _fell;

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

        private MethodInfo Hidden(string name, params System.Type[] takes)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, takes, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "TerrainGenerator." + field);
            f.SetValue(_terrain, value);
        }

        // How much the snow above a rock leans to one side, over the metres a rider comes down to it (without the ground's own noise)
        private static double Lean(Crag c)
        {
            var s = new TerrainFeatureSettings();
            double most = 0;
            for (double u = -24; u <= 6; u += 3) most = System.Math.Max(most, System.Math.Abs(TerrainFeatures.HeightOffset(Seed, s, c.X + 4, c.Z + u) - TerrainFeatures.HeightOffset(Seed, s, c.X - 4, c.Z + u)));
            return most;
        }

        // The slab with the levelest way onto it, well inside a column of chunks
        private static Crag OneSlab()
        {
            var found = new List<Crag>();
            CragLayout.InRect(Seed, new TerrainFeatureSettings(), -3000, 300, 3000, 8000, found);
            Crag best = default;
            foreach (Crag c in found)
            {
                if (c.Style != CragStyle.Slab || System.Math.Abs(c.X - System.Math.Round(c.X / ChunkSize) * ChunkSize) > 90) continue;
                if (!(best.Length > 0) || Lean(c) < Lean(best)) best = c;
            }
            Assert.Greater(best.Length, 0, "no slab to test on");
            return best;
        }

        // The chunks about it as the game scene has them, and its crags finished
        private IEnumerator Build(Crag c)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            Set("_chunkResolution", 65);
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = Hidden("GenerateChunk", typeof(Vector2Int)), carryOn = Hidden("Crags_Continue");
            int cx = Mathf.RoundToInt((float)c.X / ChunkSize);
            int first = Mathf.RoundToInt(((float)c.Z - 90f) / ChunkSize), last = Mathf.RoundToInt((float)(c.Z + c.Down + 60) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) chunk.gameObject.layer = LayerMask.NameToLayer("Ground");
            for (int i = 0; i < 40; i++) carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        // What is ridden at a place on it
        private static RaycastHit Underfoot(double x, double z)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 10000f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore), "nothing there");
            return hit;
        }

        [UnityTest]
        public IEnumerator TheIce_IsACollider_OfItsOwn_LevelWithTheDeckRoundIt()
        {
            Crag c = OneSlab();
            yield return Build(c);

            float last = float.NaN;
            for (double u = 9.5; u < 18.5; u += 0.1)
            {
                RaycastHit hit = Underfoot(c.X, c.Z + u);
                bool icy = u > CragSlabArt.IceFrom && u < CragSlabArt.IceTo;
                if (System.Math.Abs(u - CragSlabArt.IceFrom) > 0.06 && System.Math.Abs(u - CragSlabArt.IceTo) > 0.06) Assert.AreEqual(icy ? RockFaceBuilder.IceName : RockFaceBuilder.CapName, hit.collider.name, u + " m down");
                Assert.IsNotNull(RoofDeck.Of(hit.collider), "what looks for the snow looks through it");
                Assert.IsNotNull(hit.collider.GetComponent<SignedDeck>(), "it pulls like snow");
                Assert.AreEqual(hit.collider.name == RockFaceBuilder.IceName, hit.collider.GetComponentInParent<IceDeck>() != null);
                if (!float.IsNaN(last)) Assert.Less(Mathf.Abs(hit.point.y - last), 0.1f, "no step at " + u);
                last = hit.point.y;
            }

            // Its sheet is drawn over it, to be seen through or solid by what the settings are
            RockFaceBuilder slab = Underfoot(c.X, c.Z + 14).collider.GetComponentInParent<RockFaceBuilder>();
            bool drawn = false;
            foreach (MeshRenderer part in slab.GetComponentsInChildren<MeshRenderer>(true)) drawn |= part.name == CragSlabArt.IcePart && part.sharedMaterial != null;
            Assert.IsTrue(drawn);
        }

        [UnityTest]
        public IEnumerator ARiderCrossesIt_WithNoGripOnIt_AndFeelsNoEdge([Values(20f, 60f, 110f)] float kmh)
        {
            Crag c = OneSlab();
            yield return Build(c);

            yield return SetOff((float)c.X, (float)c.Z + 1f, kmh);
            var physics = _rider.GetComponent<SnowboardPhysics>();
            int slid = 0, held = 0;
            float drop = 0f;
            for (int i = 0; i < 900 && _rider.position.z < c.Z + 19 && !_fell; i++)
            {
                yield return null;
                float u = _rider.position.z - (float)c.Z;
                if (!physics.IsGrounded || u < 9f || u > 19f) continue;

                // A frame's way at the fastest of these is half a metre
                bool ice = physics.IceAmount > 0.99f;
                if (u > CragSlabArt.IceFrom + 0.6 && u < CragSlabArt.IceTo - 0.1)
                {
                    slid++;
                    Assert.IsTrue(ice, u + " m down: it holds on the ice");
                }
                else if (u < CragSlabArt.IceFrom - 0.1 || u > CragSlabArt.IceTo + 0.6)
                {
                    held++;
                    Assert.IsFalse(ice, u + " m down: no hold beside the ice");
                }
                drop = Mathf.Max(drop, Mathf.Abs(_rider.position.y - Underfoot(_rider.position.x, _rider.position.z).point.y));
            }
            Assert.IsFalse(_fell, "a wipeout on it, at " + (_rider.position.z - (float)c.Z) + " m down it");
            Assert.GreaterOrEqual(_rider.position.z, c.Z + 19, "held on it");
            Assert.Greater(slid, 5);
            Assert.Greater(held, 2);
            Assert.Less(drop, 0.35f, "neither through it nor thrown off it");
        }

        // A rider in a run, on the snow at a place and straight down the hill at this speed
        private IEnumerator SetOff(float startX, float startZ, float kmh)
        {
            GameObject rider = Make("Player");
            _rider = rider.transform;
            rider.SetActive(false);
            rider.tag = "Player";
            Assert.IsTrue(_terrain.TryGetGroundHeight(startX, startZ, out float ground));
            rider.transform.SetPositionAndRotation(new Vector3(startX, ground + 0.1f, startZ), Quaternion.identity);
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            var crash = rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            rider.SetActive(true);
            _manager.SetPlayerReference(rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 3; i++) yield return null;
            _fell = false;
            crash.OnRagdollStart += () => _fell = true;
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(new Vector3(startX, ground + 0.1f, startZ), Quaternion.identity);
            controller.enabled = true;
            physics.SetSpeedAfterRecovery(kmh);
        }
    }
}
