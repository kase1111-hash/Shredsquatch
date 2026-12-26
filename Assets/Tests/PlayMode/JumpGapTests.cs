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
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A jump gap in the trees on real chunks: its ramp is a deck with a take-off, stars hang over it, and a rider who jumps it is paid once.
    /// The generator builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class JumpGapTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<RideNote> _notes = new List<RideNote>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private JumpGapLip _lip;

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
            _lip = JumpGapLips.Of(Seed, new TerrainFeatureSettings(), CourseSection.TreeLine, 0, 0)[1];
            _notes.Clear();
            RideNews.OnNote += Note;
        }

        [TearDown]
        public override void TearDown()
        {
            RideNews.OnNote -= Note;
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

        private void Note(RideNote note) => _notes.Add(note);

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

        // The chunks from a little above the ramp to well below its landing, with their ramps
        private IEnumerator Build()
        {
            // The run first: a new one clears the mountain
            _manager.StartRun(GameMode.Standard);
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            int column = Mathf.RoundToInt((float)_lip.X / ChunkSize);
            int first = Mathf.RoundToInt(((float)_lip.Z - 60f) / ChunkSize), last = Mathf.RoundToInt(((float)_lip.Z + 120f) / ChunkSize);
            MethodInfo generate = Private("GenerateChunk", typeof(Vector2Int)), carryOn = Private("JumpGaps_Continue");
            for (int row = first; row <= last; row++) generate.Invoke(_terrain, new object[] { new Vector2Int(column, row) });
            for (int i = 0; i < 60; i++) carryOn.Invoke(_terrain, null);
            // Without the scene's prefab a chunk is on no layer of its own
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) chunk.gameObject.layer = ParkFeatureBuilder.GroundLayer;
            Physics.SyncTransforms();
            yield return null;
        }

        private RaycastHit Down(double along)
        {
            _lip.At(along, 0, out double x, out double z);
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 20000f, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore),
                "nothing under " + along);
            return hit;
        }

        private SnowboardPhysics MakeRider(double along, float kmh)
        {
            GameObject rider = Make("Rider");
            rider.SetActive(false);
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            Quaternion way = Quaternion.LookRotation(new Vector3((float)_lip.DirX, 0f, (float)_lip.DirZ));
            rider.transform.SetPositionAndRotation(Down(along).point + Vector3.up * 0.1f, way);
            rider.SetActive(true);
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(Down(along).point + Vector3.up * 0.1f, way);
            controller.enabled = true;
            Physics.SyncTransforms();
            physics.SetSpeedAfterRecovery(kmh);
            return physics;
        }

        private JumpGapDirector MakeDirector()
        {
            var camera = Make("Camera").AddComponent<Camera>();
            camera.gameObject.tag = "MainCamera";
            Vector3 lip = Down(-1).point;
            var way = new Vector3((float)_lip.DirX, 0f, (float)_lip.DirZ);
            camera.transform.position = lip - way * 30f + Vector3.up * 9f;
            camera.transform.LookAt(lip);
            var director = Make("JumpGapDirector").AddComponent<JumpGapDirector>();
            director.SetTerrain(_terrain);
            return director;
        }

        [UnityTest]
        public IEnumerator TheRamp_IsADeckWithATakeOff()
        {
            yield return Build();
            RaycastHit deck = Down(-0.1);
            Assert.IsNull(deck.collider.GetComponent<TerrainChunk>(), "the ramp, not the snow under it");
            Assert.IsTrue(deck.collider.CompareTag("Untagged"));
            _lip.At(-0.1, 0, out double x, out double z);
            Assert.AreEqual(_terrain.GroundHeightAt((float)x, (float)z) + _lip.Rise, deck.point.y, 0.25);

            RampZone zone = null;
            foreach (RampZone other in Object.FindObjectsByType<RampZone>(FindObjectsSortMode.None))
            {
                if (other.transform.IsChildOf(deck.collider.transform)) zone = other;
            }
            Assert.IsNotNull(zone);
            Assert.IsTrue(zone.Takeoff);
            Assert.IsTrue(zone.GetComponent<BoxCollider>().bounds.Contains(deck.point + Vector3.up * 0.8f));
        }

        [UnityTest]
        public IEnumerator Stars_HangOverTheTakeOff()
        {
            yield return Build();
            JumpGapDirector director = MakeDirector();
            int marked = 0;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                if (director.Marked > 0 && director.Renderer != null && director.Renderer.enabled) marked++;
            }
            Assert.Greater(director.Count, 0);
            Assert.Greater(marked, 60);
            Assert.AreEqual(0, director.Cleared);
        }

        [UnityTest]
        public IEnumerator JumpedAndLanded_ItPaysOnce_AndSaysItsName([Values(true, false)] bool jump)
        {
            yield return Build();
            JumpGapDirector director = MakeDirector();
            SnowboardPhysics physics = MakeRider(-30, jump ? 85f : 25f);
            director.SetPlayer(physics.gameObject);

            bool jumped = false;
            for (int i = 0; i < 420; i++)
            {
                yield return null;
                Vector3 at = physics.transform.position;
                double along = _lip.Along(at.x, at.z);
                if (!jump || jumped || along < -1.2 || !physics.IsGrounded) continue;
                physics.ApplyJumpForce(13f, 0f);    // a full charge off a small ramp
                jumped = true;
            }

            var gaps = new List<RideNote>();
            foreach (RideNote note in _notes) if (note.Kind == RideNoteKind.GapCleared) gaps.Add(note);
            if (!jump)
            {
                Assert.AreEqual(0, gaps.Count, "too slow: nothing is said");
                Assert.AreEqual(0, director.Cleared);
                yield break;
            }
            Assert.IsTrue(jumped);
            Assert.AreEqual(1, gaps.Count);
            Assert.AreEqual(JumpGapLayout.Of(Seed, new TerrainFeatureSettings(), CourseSection.TreeLine, 0, 0)[1].Name, gaps[0].Text);
            Assert.AreEqual(JumpGapRules.PointsFor(_lip.Gap), gaps[0].Points);
            Assert.AreEqual(1, _manager.CurrentRun.TimesFrom(ScoreSource.JumpGap));
        }
    }
}
