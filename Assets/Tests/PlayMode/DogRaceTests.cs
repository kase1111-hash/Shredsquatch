using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Sleighs;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A dogsled race on real snow: everybody waits at the gate until the way is known, counts down and goes; a race that was cut off goes on in the
    /// same lap; and all of it is gone with the race. And the camp by the ice river in any other mode, where a rider who stops is told a story or
    /// asked whether they would like the sled. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class DogRaceTests
    {
        private const float StartZ = 40f;
        private const int Seed = 42;

        // The player's own, set aside
        private static readonly string[] Keys =
        {
            "PlayerProgress", "Achievements", "LocalLeaderboard", GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey,
            KeptRunStore.Key, KeptRunStore.BankedKey
        };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<string> _said = new List<string>();
        private readonly List<DogRaceState> _states = new List<DogRaceState>();
        private float _savedCaptureDeltaTime;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private PlayerController _player;
        private CourseOriginShifter _shifter;
        private DogRaceDirector _race;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedPrefs.Clear();
            foreach (string key in Keys)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            KeptRunStore.Enabled = true;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _said.Clear();
            _states.Clear();
            ToyEvents.Shouted += Listen;
            DogRaceEvents.OnState += Note;
            yield return Open();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ToyEvents.Shouted -= Listen;
            DogRaceEvents.OnState -= Note;
            KeptRunStore.Enabled = false;
            KeptRunStore.HasPage = false;
            KeptRunStore.PageText = string.Empty;
            yield return Close();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            foreach (string key in Keys)
            {
                if (_savedPrefs.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        #region The race

        [UnityTest]
        public IEnumerator ARace_WaitsAtTheGate_CountsDown_AndAllFourGo()
        {
            DogRacePlace gate = DogRaceStart.At(Seed, 0, 0);
            _manager.StartRun(GameMode.DogSled);
            yield return null;
            Assert.IsTrue(_race.IsOn);
            Assert.AreEqual(gate.RowZ, RiderZ, 1.5, "in the row");
            Assert.AreEqual(gate.RiderX, _rider.transform.position.x, 1.0);

            // Nobody goes anywhere, however long it takes
            float share = 0f;
            for (int i = 0; i < 3000 && _race.State == DogRaceState.GettingReady; i++)
            {
                Assert.GreaterOrEqual(_race.ReadyShare, share);
                share = _race.ReadyShare;
                Assert.AreEqual(gate.RowZ, RiderZ, 1.5);
                yield return null;
            }
            Assert.AreEqual(DogRaceState.Counting, _race.State);
            Assert.AreEqual(3, Teams("Dogsled race"), "three teams beside the rider");
            Assert.IsTrue(Shown("Gate cloth"));
            for (int i = 0; i < 240 && _race.State == DogRaceState.Counting; i++)
            {
                Assert.AreEqual(gate.RowZ, RiderZ, 1.5);
                yield return null;
            }
            Assert.AreEqual(DogRaceState.Racing, _race.State);
            Assert.IsFalse(_physics.MovementLocked, "off they go");
            for (int i = 0; i < 600; i++) yield return null;
            Assert.AreEqual(DogRaceState.Racing, _race.State);
            for (int i = 0; i < DogRaceRules.Rivals; i++) Assert.Greater(_race.Rivals[i].Z, gate.RowZ + 40, "rival " + i);
            Assert.AreEqual(10, _race.Clock.RaceSeconds, 0.5);
            Assert.Greater(RiderZ, gate.RowZ + 15);
            CollectionAssert.AreEqual(new[] { DogRaceState.GettingReady, DogRaceState.Counting, DogRaceState.Racing }, _states);

            // Back at the title nothing of it is left
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(_race.IsOn);
            Assert.AreEqual(0, Teams("Dogsled race"));
            Assert.IsFalse(Shown("Gate cloth"));
            Assert.IsFalse(_physics.MovementLocked);

            // Nor in the next run, of another mode
            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(_race.IsOn);
            Assert.AreEqual(0, Teams("Dogsled race"));
        }

        [UnityTest]
        public IEnumerator ARaceCutOff_GoesOn_InTheSameLap()
        {
            _manager.StartRun(GameMode.DogSled);
            yield return Racing();
            for (int i = 0; i < 480; i++) yield return null;
            double seconds = _race.Clock.RaceSeconds, z = RiderZ;
            var rivals = new double[DogRaceRules.Rivals];
            for (int i = 0; i < rivals.Length; i++) rivals[i] = _race.Rivals[i].Z;
            _manager.KeepRun();

            yield return Close();
            yield return Open();
            Assert.IsNotNull(_manager.CutOffRun, "the title has it");
            Assert.IsTrue(_manager.CutOffRun.Race.On);
            Assert.IsTrue(_manager.ContinueRun());
            yield return null;
            Assert.IsTrue(_race.IsOn);
            Assert.AreEqual(z, RiderZ, 60, "where they were");
            for (int i = 0; i < 3000 && _race.State == DogRaceState.GettingReady; i++) yield return null;
            Assert.AreEqual(DogRaceState.Counting, _race.State, "a moment to find one's feet");
            Assert.AreEqual(seconds, _race.Clock.RaceSeconds, 0.1);

            // The page is closed again in that very moment: the race is still there
            KeptRace again = null;
            System.Action<KeptRun> look = run => again = run.Race;
            _manager.OnRunKept += look;
            _manager.KeepRun();
            _manager.OnRunKept -= look;
            Assert.IsNotNull(again);
            Assert.IsTrue(again.On, "a race about to go on is kept");
            Assert.AreEqual(seconds, again.RaceSeconds, 0.1);
            for (int i = 0; i < rivals.Length; i++) Assert.AreEqual(rivals[i], _race.Rivals[i].Z, 1.0, "rival " + i);
            yield return Racing();
            for (int i = 0; i < 60; i++) yield return null;
            Assert.Greater(_race.Clock.RaceSeconds, seconds + 0.5);
            Assert.AreEqual(0, _race.Clock.Laps);
        }

        #endregion

        #region The camp

        [UnityTest]
        public IEnumerator TheMusher_TellsWhoeverStops_HowItCameToThat_InOrder()
        {
            DogRacePlace camp = DogRaceStart.At(Seed, 0, 0);
            yield return AtTheCamp(camp);
            Assert.AreEqual(1, Teams("Sled camp"), "her hurt dog");
            foreach (string thing in new[] { "Camp Mat", "Camp Board", "Camp Tent", "Camp Wreck", "Camp Seat", "Camp Fire", "Camp Blanket" }) Assert.IsTrue(Shown(thing), thing);
            Assert.IsEmpty(_said, "nothing to be heard beside the mat");

            Stop(camp);
            yield return null;
            for (int i = 0; i < 15 * 60 && Told() < DogRaceText.StoryLines; i++)
            {
                Stop(camp);
                yield return null;
            }
            Assert.AreEqual(DogRaceWelcome.NoLeader, _race.Welcome);
            var story = new List<string>();
            for (int i = 0; i < DogRaceText.StoryLines; i++) story.Add(DogRaceText.Camp(false, i));
            CollectionAssert.AreEqual(story, _said);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "the run goes on all the while");

            // And that was it, for as long as they stay
            for (int i = 0; i < 300; i++)
            {
                Stop(camp);
                yield return null;
            }
            Assert.AreEqual(story.Count, _said.Count);
        }

        [UnityTest]
        public IEnumerator WhoeverMayRide_IsAskedOnce_ForEachTimeTheyStop()
        {
            _manager.TellDogStory(DogStorySteps.Told);
            _manager.TellDogStory(DogStorySteps.Found);
            Assert.IsTrue(_manager.Progress.IsModeUnlocked(GameMode.DogSled));
            int asked = 0;
            _manager.OnSledCamp += () => asked++;
            DogRacePlace camp = DogRaceStart.At(Seed, 0, 0);
            yield return AtTheCamp(camp);
            for (int turn = 1; turn <= 2; turn++)
            {
                for (int i = 0; i < 60 && asked < turn; i++)
                {
                    Stop(camp);
                    yield return null;
                }
                Assert.AreEqual(turn, asked);
                Assert.AreEqual(GameState.Paused, _manager.CurrentState);
                _manager.ResumeGame();
                for (int i = 0; i < 60; i++)
                {
                    Stop(camp);
                    yield return null;
                }
                Assert.AreEqual(turn, asked, "not again while they stay on it");

                // Off it, and back
                Put(camp.Out(52), camp.StartZ + 16);
                yield return null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator InARace_TheCampStandsThereToo_AndAsksNobody()
        {
            _manager.TellDogStory(DogStorySteps.Told);
            _manager.TellDogStory(DogStorySteps.Found);
            _manager.StartRun(GameMode.DogSled);
            yield return Racing();
            Assert.IsTrue(Shown("Camp Tent"));
            DogRacePlace camp = DogRaceStart.At(Seed, 0, 0);
            for (int i = 0; i < 60; i++)
            {
                Stop(camp);
                yield return null;
            }
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(DogRaceWelcome.Nothing, _race.Welcome);
        }

        #endregion

        #region The little world

        private IEnumerator Open()
        {
            CourseOrigin.Reset();
            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;
            _rider = Make("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            SetField(_terrain, "_loadDistance", 200f);
            SetField(_terrain, "_unloadDistance", 500f);
            _terrain.SetSeed(Seed);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start is on loaded snow");
            _rider.transform.position = new Vector3(0f, ground + 0.05f, StartZ);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            _rider.AddComponent<RideSwitcher>();
            _manager.SetPlayerReference(_rider.transform);

            _shifter = Make("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            _race = Make("GameModes").AddComponent<DogRaceDirector>();
            _race.SetPlayer(_rider);
            _race.SetTerrain(_terrain);
            yield return null;
        }

        private IEnumerator Close()
        {
            for (int i = _made.Count - 1; i >= 0; i--) if (_made[i] != null) Object.Destroy(_made[i]);
            _made.Clear();
            Time.timeScale = 1f;
            yield return null;
            yield return null;
            CourseOrigin.Reset();
        }

        private void Listen(ShoutInfo shout) => _said.Add(shout.Text);
        private void Note(DogRaceState state) => _states.Add(state);

        private double RiderZ => CourseOrigin.CourseZ(_rider.transform.position.z);

        // Lines of the story among all that was said
        private int Told()
        {
            int told = 0;
            for (int i = 0; i < DogRaceText.StoryLines; i++) if (_said.Contains(DogRaceText.Camp(false, i))) told++;
            return told;
        }

        private IEnumerator Racing()
        {
            for (int i = 0; i < 4000 && _race.State != DogRaceState.Racing; i++) yield return null;
            Assert.AreEqual(DogRaceState.Racing, _race.State);
        }

        // An ordinary run, come as far as the river's head: beside the mat until the camp stands
        private IEnumerator AtTheCamp(DogRacePlace camp)
        {
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _shifter.MoveCourseTo(camp.StartZ + 16, (float)camp.Out(52));
            for (int i = 0; i < 600 && !Shown("Camp Blanket"); i++)
            {
                Put(camp.Out(52), camp.StartZ + 16);
                yield return null;
            }
            Assert.IsTrue(Shown("Camp Blanket"), "the camp stands");
        }

        // On the mat and slow: put back to its head whenever they have slid too far or too fast. In between the board lies on the snow as in any ride
        private void Stop(DogRacePlace camp)
        {
            if (camp.OnTheMat(_rider.transform.position.x, RiderZ + 4) && _physics.CurrentSpeedKmh < 15f) return;
            Put(0.5 * (camp.MatFromX + camp.MatToX), camp.MatFromZ + 2);
        }

        private void Put(double x, double courseZ)
        {
            float z = CourseOrigin.WorldZ(courseZ);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight((float)x, z, out float ground), "loaded snow at " + courseZ);
            _player.StartFrom(new Vector3((float)x, ground + 0.02f, z), Quaternion.identity);
        }

        // The teams to be seen under something of the director's
        private int Teams(string under)
        {
            Transform root = _race.transform.Find(under);
            if (root == null) return 0;
            int shown = 0;
            foreach (DogTeam team in root.GetComponentsInChildren<DogTeam>(false)) if (team.IsShown) shown++;
            return shown;
        }

        private bool Shown(string name)
        {
            foreach (Transform t in _race.GetComponentsInChildren<Transform>(false)) if (t.name == name) return true;
            return false;
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        private static void SetField(object on, string name, object value)
        {
            FieldInfo field = on.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            field.SetValue(on, value);
        }

        #endregion
    }
}
