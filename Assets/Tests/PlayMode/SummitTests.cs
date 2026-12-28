using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Lifts;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The busy top of the mountain in the game's own snow: it stands behind the title, a rider with no hands on the board comes
    /// down the belt and past all of it without a touch, three people have a tip for them, and starting over leaves no two of anything.
    /// Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class SummitTests : InputTestFixture
    {
        private const int Seed = 42;

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<ShoutInfo> _shouts = new List<ShoutInfo>();
        private readonly HashSet<string> _hit = new HashSet<string>();
        private readonly Collider[] _near = new Collider[64];
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private PeopleDirector _people;
        private LiftDirector _lifts;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private PlayerController _player;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);
            CourseOrigin.Reset();
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = true;
            _shouts.Clear();
            _hit.Clear();
            ToyEvents.Shouted += Hear;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            ToyEvents.Shouted -= Hear;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            ControlScheme.SetTouch(false);
            CourseOrigin.Reset();
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            base.TearDown();
        }

        private void Hear(ShoutInfo shout) => _shouts.Add(shout);

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, field);
            f.SetValue(_terrain, value);
        }

        // The top of the mountain as the title shows it: its snow, its people, its lift, and somebody at the start line. board: a rider
        // who rides, or only a place that a test moves
        private IEnumerator Title(bool board)
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            if (board)
            {
                var controller = _rider.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.3f;
                controller.center = new Vector3(0f, 0.9f, 0f);
                _rider.AddComponent<PlayerInput>();
                _physics = _rider.AddComponent<SnowboardPhysics>();
                _rider.AddComponent<JumpController>();
                _crash = _rider.AddComponent<CrashHandler>();
                _player = _rider.AddComponent<PlayerController>();
            }

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            // The game scene's own mountain: a TerrainGenerator with nothing set makes a far steeper one
            Set("_chunkResolution", 65);
            Set("_loadDistance", 512f);
            Set("_unloadDistance", 768f);
            Set("_heightMultiplier", 50f);
            Set("_noiseScale", 200f);
            _terrain.SetSeed(Seed);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            if (board) _physics.SetTerrain(_terrain);
            Physics.SyncTransforms();

            PlaceAt(0f, 0f);
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            _people = Make("People").AddComponent<PeopleDirector>();
            _people.SetPlayer(_rider);
            _people.SetTerrain(_terrain);
            _lifts = Make("LiftDirector").AddComponent<LiftDirector>();
            _lifts.SetPlayer(_rider);
            _lifts.SetTerrain(_terrain);
            yield return Frames(60);
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
        }

        private void PlaceAt(float x, float z)
        {
            _rider.transform.position = new Vector3(x, Top(x, z).point.y + 0.1f, z);
        }

        // What is ridden at (x, z)
        private RaycastHit Top(float x, float z)
        {
            var top = new RaycastHit();
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 5000f, z), Vector3.down, 20000f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(_rider.transform)) continue;
                if (top.collider == null || hit.distance < top.distance) top = hit;
            }
            Assert.IsNotNull(top.collider, "no snow at " + x + ", " + z);
            return top;
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static int CountOf(string name) => Object.FindObjectsOfType<Transform>().Count(t => t.name == name);

        private void NoTwoOfAnything(string when)
        {
            Assert.AreEqual(1, CountOf(TerrainGenerator.SummitName), when + ": the huts");
            Assert.AreEqual(1, CountOf(TerrainGenerator.SummitBlocksName), when);
            Assert.AreEqual(1, CountOf(TerrainGenerator.SummitDeckName), when);
            Assert.AreEqual(1, CountOf(LiftDirector.SummitBoardName), when + ": the lift");

            int pool = TerrainGenerator.LightTreeLine ? PersonRules.LightPool : PersonRules.Pool;
            Assert.That(_people.ActiveCount, Is.InRange(5, pool), when);
            Assert.LessOrEqual(_people.People.Count, pool, when);
            var keys = new HashSet<int>();
            foreach (PersonActor person in _people.People)
            {
                if (person.IsActive) Assert.IsTrue(keys.Add(person.Key), when + ": one body a person");
            }

            var chairs = new List<Vector3>();
            foreach (Transform pair in Object.FindObjectsOfType<Transform>().Where(t => t.name == LiftDirector.PairName))
            {
                Assert.IsFalse(chairs.Any(c => (c - pair.position).sqrMagnitude < 4f), when + ": two chairs in one place");
                chairs.Add(pair.position);
            }
            Assert.Greater(chairs.Count, 0, when + ": people on the chairs");
        }

        [UnityTest]
        public IEnumerator BehindTheTitle_TheTopIsBusy_AndNobodySaysAWord()
        {
            yield return Title(false);
            NoTwoOfAnything("at the title");
            yield return Frames(300);
            Assert.IsEmpty(_shouts.Select(s => s.Text));
            Assert.IsTrue(_lifts.RootOf(SummitLayout.Lift(_terrain.Features)) != null);

            // A rider is put down on the belt, not on a roof
            Assert.AreEqual(SnowBeltSolid.DeckName, Top(0f, 0f).collider.name);

            // Whoever is about stands on the snow or on the terrace
            foreach (PersonActor person in _people.People)
            {
                if (!person.IsShown || person.Spot.Activity == PersonActivity.Sit) continue;
                Vector3 at = person.transform.position;
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(at.x, at.z, out float snow));
                Assert.That(at.y - snow, person.Spot.Raised ? Is.InRange(0.1f, 2.5f) : Is.InRange(-0.2f, 0.3f), $"at {at}");
            }
        }

        [UnityTest]
        public IEnumerator WithNoHands_ARiderComesDownPastAllOfIt_WithoutATouch()
        {
            yield return Title(true);
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _player.StartFrom(new Vector3(0f, Top(0f, 0f).point.y + 0.1f, 0f), Quaternion.identity);

            float atTheEnd = 0f;
            Transform blocks = Object.FindObjectsOfType<Transform>().Single(t => t.name == TerrainGenerator.SummitBlocksName);
            for (int i = 0; i < 1500 && _rider.transform.position.z < 190f; i++)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                Assert.IsFalse(_crash.IsDown, "down at " + at);
                if (atTheEnd == 0f && at.z >= 28f) atTheEnd = _physics.CurrentSpeedKmh;
                int near = Physics.OverlapSphereNonAlloc(at + Vector3.up, 2f, _near, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < near; k++)
                {
                    if (_near[k].transform.IsChildOf(blocks) || _near[k].transform.IsChildOf(_lifts.transform)) _hit.Add(_near[k].name);
                }
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, 190f, "got there");
            Assert.That(atTheEnd, Is.InRange(87f, 95f), "the belt does what it did");
            Assert.IsEmpty(_hit);
        }

        // Down the middle, up to 28 m/s over the belt's 26 m, and heard on the way
        private IEnumerator RideBy()
        {
            _shouts.Clear();
            float z = 0f, speed = 0f;
            for (int i = 0; i < 900 && z < 230f; i++)
            {
                speed = Mathf.Min(28f, speed + 28f * 28f / 52f / 60f);
                z += speed / 60f;
                PlaceAt(0f, z);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ARunHearsThreeTips_InTheWordsOfItsControls([Values(false, true)] bool touch)
        {
            yield return Title(false);
            ControlScheme.SetTouch(touch);
            _manager.StartRun(GameMode.Standard);
            PlaceAt(0f, 0f);
            yield return RideBy();

            string heard = string.Join(" | ", _shouts.Select(s => s.Text));
            Assert.AreEqual(AdviceClock.Stages, _shouts.Count, heard);
            AdviceVoice[] voices = _shouts.Select(s => LiftAdvice.Lines.Single(l => l.Words(touch) == s.Text).Voice).ToArray();
            Assert.AreEqual(AdviceVoice.Attendant, voices[0], heard);
            Assert.AreEqual(3, voices.Distinct().Count(), heard);
        }

        [UnityTest]
        public IEnumerator StartedOverThreeTimes_ThereAreNoTwoOfAnything_AndOneTipARun()
        {
            yield return Title(false);
            string last = null;
            for (int run = 0; run < 4; run++)
            {
                _shouts.Clear();
                _manager.StartRun(GameMode.Standard);
                // As the scene does it for a mountain that has been ridden
                PlaceAt(0f, 0f);
                _terrain.RebuildForNewRun();
                Physics.SyncTransforms();
                PlaceAt(0f, 0f);
                yield return Frames(75);

                NoTwoOfAnything("run " + run);
                Assert.AreEqual(1, _shouts.Count, "one tip a start: " + string.Join(" | ", _shouts.Select(s => s.Text)));
                Assert.AreNotEqual(last, _shouts[0].Text, "and something new each time");
                last = _shouts[0].Text;
            }

            // And a rider who only stands there hears no more
            yield return Frames(400);
            Assert.AreEqual(1, _shouts.Count);
        }
    }
}
