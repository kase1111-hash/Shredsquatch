using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Lake;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Powerups;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A run cut off by the page and ridden on after it has loaded again, in a scene built the way the game builds
    /// it (SceneInitializer, on bare snow): the chase, the bonus every ten kilometres, the gold skis, the visits and
    /// the rescue go on as they were. The page's end is everything being destroyed with no run recorded. Every
    /// frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class KeptSystemsTests
    {
        private static readonly string[] Keys =
        {
            "PlayerProgress", "Achievements", "LocalLeaderboard", "RunTape", "RunTapeEasy", "RunTapeHard", "RunTapeExtreme",
            KeptRunStore.Key, "LastBankedRun"
        };

        private readonly string[] _saved = new string[Keys.Length];
        private HashSet<GameObject> _before;
        private bool _savedEnabled;
        private float _savedCaptureDeltaTime;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private PowerupManager _powerups;
        private PowerupSpawner _spawner;
        private SceneInitializer _scene;
        private KeptRun _lastKept;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // This is about what a run keeps: the many systems a scene build starts may complain about what a
            // test scene lacks
            LogAssert.ignoreFailingMessages = true;
            for (int i = 0; i < Keys.Length; i++)
            {
                _saved[i] = PlayerPrefs.HasKey(Keys[i]) ? PlayerPrefs.GetString(Keys[i]) : null;
                PlayerPrefs.DeleteKey(Keys[i]);
            }
            _savedEnabled = KeptRunStore.Enabled;
            KeptRunStore.Enabled = true;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            CourseOrigin.Reset();
            _before = new HashSet<GameObject>(Roots());
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return ClosePage();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            KeptRunStore.Enabled = _savedEnabled;
            for (int i = 0; i < Keys.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Keys[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Keys[i]);
            }
            PlayerPrefs.Save();
            LogAssert.ignoreFailingMessages = false;
        }

        #region The page

        /// <summary>The page has loaded and shows the title. The Sasquatch is made so many seconds from now.</summary>
        private IEnumerator LoadPage(float sasquatchAfter)
        {
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            Set(_terrain, "_loadDistance", 300f);
            Set(_terrain, "_unloadDistance", 700f);
            _terrain.SetSeed(42);
            _terrain.Features.Enabled = false;
            _manager = new GameObject("GameManager").AddComponent<GameManager>();

            _rider = new GameObject("Player") { tag = "Player" };
            _rider.transform.position = new Vector3(0f, _terrain.ModelledGroundHeight(0f, 0f) + 0.05f, 0f);
            var body = _rider.AddComponent<CharacterController>();
            body.height = 1.8f;
            body.radius = 0.3f;
            body.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<PlayerController>();
            _powerups = _rider.AddComponent<PowerupManager>();
            _spawner = new GameObject("PowerupSpawner").AddComponent<PowerupSpawner>();
            _spawner.SetPlayerReference(_rider.transform);

            var build = new GameObject("SceneInitializer");
            build.SetActive(false);
            _scene = build.AddComponent<SceneInitializer>();
            Set(_scene, "_sasquatchSpawnDelay", sasquatchAfter);
            build.SetActive(true);
            _lastKept = null;
            yield return null;
            yield return null;
            _manager.OnRunKept += run => _lastKept = run;       // after everyone who puts a part in
        }

        // Nothing is told that it ends: no run is recorded
        private IEnumerator ClosePage()
        {
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            yield return null;
            yield return null;
            Time.timeScale = 1f;
            CourseOrigin.Reset();
        }

        private IEnumerator RideAt(double courseZ)
        {
            CourseOriginShifter.Instance.MoveCourseTo(courseZ);
            _physics.ApplyBoost(14f);
            yield return Frames(60);     // the last open snow is known from riding over it
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
        }

        private IEnumerator ReloadAndRideOn(float sasquatchAfter)
        {
            _manager.KeepRun();
            yield return ClosePage();
            yield return LoadPage(sasquatchAfter);
            Assert.IsNotNull(_manager.CutOffRun, "the run that was cut off is there");
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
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

        private static FieldInfo Field(object on, string name)
        {
            FieldInfo field = on.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, on.GetType().Name + "." + name);
            return field;
        }

        private static void Set(object on, string name, object value) => Field(on, name).SetValue(on, value);

        private static T Get<T>(object on, string name) => (T)Field(on, name).GetValue(on);

        // Those on the mountain, switched off ones too, but not the mould they are cast from
        private static List<SasquatchAI> Sasquatches()
        {
            var all = new List<SasquatchAI>(Object.FindObjectsByType<SasquatchAI>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            all.RemoveAll(ai => ai.gameObject.scene.name == null || ai.name.EndsWith("_Procedural"));
            return all;
        }

        private SasquatchAI TheSasquatch()
        {
            GameObject made = _scene.GetSasquatch();
            return made != null ? made.GetComponent<SasquatchAI>() : null;
        }

        private float PaceBy(ChaseTuning tuning, SasquatchAI ai)
        {
            float grade = (float)CourseMap.Grade(CourseOrigin.CourseZ(ai.transform.position.z));
            return ChaseRules.Pace(_manager.CurrentRun.Distance, ai.Generation, ai.ChaseGap, false, grade, tuning);
        }

        #endregion

        #region The Sasquatch

        // It is made while the run is on, half a second in, and comes out past its first five kilometres
        private IEnumerator BeHunted(Difficulty difficulty)
        {
            _manager.StartRun(GameMode.Standard, difficulty);
            yield return Frames(45);
            Assert.IsNotNull(TheSasquatch(), "made half a second in");
            yield return RideAt(6500.0);
            Assert.IsTrue(TheSasquatch().IsActive);
        }

        [UnityTest]
        public IEnumerator MadeWhileTheFirstRunIsOn_ItHuntsByThatRunsDifficulty()
        {
            yield return LoadPage(0.5f);
            yield return BeHunted(Difficulty.Hard);
            SasquatchAI ai = TheSasquatch();
            Assert.AreEqual(ChaseTuning.Hard.FirstGap, ai.ChaseGap, 40f, "Hard's first one, not Normal's");
            yield return null;
            Assert.AreEqual(PaceBy(ChaseTuning.Hard, ai), ai.ChasePace, 0.3f);
        }

        [UnityTest]
        public IEnumerator RiddenOnAsThePageHasLoaded_ThereIsOneSasquatch_WithTheHuntItHad()
        {
            yield return LoadPage(0.5f);
            yield return BeHunted(Difficulty.Hard);
            SasquatchAI ai = TheSasquatch();

            // One escaped, and the next on the hunt
            CourseOriginShifter.Instance.MoveCourseTo(7900.0);
            yield return null;
            Assert.AreEqual(1, ai.Escapes);
            ai.TickGone(ChaseTuning.Hard.RespawnMaxSeconds + 1f);
            Assert.IsTrue(ai.IsActive);
            yield return RideAt(8000.0);
            Assert.IsTrue(ai.IsActive);
            int escapesPaid = _manager.CurrentRun.PointsFrom(ScoreSource.Escape);
            Assert.AreEqual(ChaseRules.EscapePoints, escapesPaid);

            yield return ReloadAndRideOn(1f);
            KeptRun cut = _manager.CutOffRun;
            Assert.IsTrue(cut.HuntActive);
            Assert.IsNull(_scene.GetSasquatch(), "not made yet: half a minute in the game");
            float gap = ChaseCycle.RideOnGap(cut.HuntGap, ChaseTuning.Hard);

            Assert.IsTrue(_manager.ContinueRun());
            ai = TheSasquatch();
            Assert.IsNotNull(ai, "made at once");
            Assert.IsTrue(ai.IsActive, "and on the hunt in the same frame");
            Assert.AreEqual(gap, ai.ChaseGap, 0.01f);
            Assert.GreaterOrEqual(ai.ChaseGap, ChaseTuning.Hard.LodgeMinGap);

            yield return null;
            yield return null;
            Assert.IsTrue(ai.IsActive && ai.gameObject.activeSelf, "its first frame does not switch it off again");
            Assert.AreEqual(1, ai.Generation);
            Assert.AreEqual(1, ai.Escapes);
            Assert.AreEqual(gap, ai.ChaseGap, 5f);
            Assert.AreEqual(PaceBy(ChaseTuning.Hard, ai), ai.ChasePace, 0.3f);

            // The time it would have been made comes, and goes
            yield return Frames(90);
            Assert.AreEqual(1, Sasquatches().Count, "never two");
            Assert.AreSame(ai, TheSasquatch());
            Assert.AreEqual(1, ai.Generation, "the same one still");
            Assert.AreEqual(escapesPaid, _manager.CurrentRun.PointsFrom(ScoreSource.Escape), "an escape pays once");
        }

        [UnityTest]
        public IEnumerator RightOnTheRidersHeels_ItComesOnFromAsFarAsAfterTheLodge()
        {
            yield return LoadPage(0.5f);
            yield return BeHunted(Difficulty.Normal);
            SasquatchAI ai = TheSasquatch();
            ai.transform.position = _rider.transform.position + Vector3.back * 30f;
            yield return null;
            Assert.Less(ai.ChaseGap, 40f);

            yield return ReloadAndRideOn(30f);
            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(ChaseTuning.Normal.LodgeMinGap, TheSasquatch().ChaseGap, 0.01f);
        }

        [UnityTest]
        public IEnumerator BetweenTwo_TheNextIsAsLongOffAsItWas()
        {
            yield return LoadPage(0.5f);
            yield return BeHunted(Difficulty.Normal);
            CourseOriginShifter.Instance.MoveCourseTo(7900.0);
            yield return RideAt(8000.0);
            Assert.IsTrue(TheSasquatch().IsGone);

            yield return ReloadAndRideOn(1f);
            float rest = _manager.CutOffRun.RespawnDelay - _manager.CutOffRun.GoneSeconds;
            Assert.Greater(rest, 10f);
            Assert.IsTrue(_manager.ContinueRun());
            yield return Frames(90);
            SasquatchAI ai = TheSasquatch();
            Assert.AreEqual(1, Sasquatches().Count);
            Assert.IsTrue(ai.IsGone);
            Assert.IsFalse(ai.gameObject.activeSelf);
            ai.TickGone(rest - 5f);
            Assert.IsTrue(ai.IsGone);
            ai.TickGone(6f);
            Assert.IsTrue(ai.IsActive);
            Assert.AreEqual(1, ai.Generation);
        }

        #endregion

        #region What pays once, and what the rider has

        [UnityTest]
        public IEnumerator TheTenKilometres_TheGoldSkis_AndTheNextPowerup_AreAsTheyWere()
        {
            yield return LoadPage(30f);
            _manager.StartRun(GameMode.Standard);
            yield return RideAt(10600.0);
            Assert.AreEqual(1, _manager.CurrentRun.TimesFrom(ScoreSource.Sweat));
            Assert.IsTrue(_powerups.AwardGoldSkis());

            yield return ReloadAndRideOn(30f);
            int told = 0;
            _powerups.OnGoldSkis += on => told += on ? 1 : 100;
            Assert.IsTrue(_manager.ContinueRun());
            Assert.IsTrue(_powerups.HasGoldSkis);
            Assert.AreEqual(1, told, "the rider's look and the HUD hear of them");
            Assert.AreEqual(_manager.CurrentRun.Distance, Get<float>(_spawner, "_lastPowerupDistance"), 0.001f, "no power-up for nothing");

            yield return Frames(10);
            Assert.AreEqual(1, _manager.CurrentRun.TimesFrom(ScoreSource.Sweat));
            Assert.AreEqual(ChaseRules.SweatPointsPerStep, _manager.CurrentRun.PointsFrom(ScoreSource.Sweat));
            Assert.AreEqual(1, Object.FindAnyObjectByType<SweatBonus>().StepsPassed);

            // And another run has none of it
            _manager.StartRun(GameMode.Standard);
            Assert.IsFalse(_powerups.HasGoldSkis);
            Assert.AreEqual(0, Object.FindAnyObjectByType<SweatBonus>().StepsPassed);
        }

        [UnityTest]
        public IEnumerator WhatHasBeenVisited_StaysVisited()
        {
            yield return LoadPage(30f);
            _manager.StartRun(GameMode.Standard);
            yield return RideAt(1500.0);
            double bar = CourseMap.SectionStart(CourseSection.Lodge, 0) + LodgePlan.MatV0;
            RunStats run = _manager.CurrentRun;
            run.CoinsCollected = 200;
            Coffee().Note(7.0, bar, run.BuyCoffee(), run);
            Get<CurlingVisit>(CurlingDirector.Instance, "_visit").Note(0, 1);
            Set(NpcDirector.Instance, "_muggedCycle", 0);
            Set(LakeLifeDirector.Instance, "_paidGoal", 50001L);

            yield return ReloadAndRideOn(30f);
            Coffee().Forget();      // as a page just loaded has it
            Assert.IsTrue(_manager.ContinueRun());
            Assert.AreEqual(1, _manager.CurrentRun.Coffees);
            Assert.IsFalse(Coffee().MaySell(7.0, bar, _manager.CurrentRun));
            Assert.IsFalse(Get<CurlingVisit>(CurlingDirector.Instance, "_visit").MayPlay(0, 1));
            Assert.AreEqual(0, Get<int>(NpcDirector.Instance, "_mogulCycle"));
            Assert.AreEqual(50001L, Get<long>(LakeLifeDirector.Instance, "_paidGoal"));
            Assert.AreEqual(-1L, Get<long>(LakeLifeDirector.Instance, "_paidPass"));
        }

        private static CoffeeVisit Coffee()
        {
            FieldInfo field = typeof(CoffeeMat).GetField("s_visit", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "CoffeeMat.s_visit");
            return (CoffeeVisit)field.GetValue(null);
        }

        #endregion

        #region The rescue, and runs already lost

        [UnityTest]
        public IEnumerator TheSkiersBroughtIn_AreStillBroughtIn()
        {
            yield return LoadPage(30f);
            _manager.StartRun(GameMode.Rescue);
            yield return RideAt(4000.0);
            RescueDirector.Instance.Run.Restore(2, 2, 2600, 0.0, CourseOrigin.CourseZ(_rider.transform.position.z));
            yield return null;
            Assert.AreEqual(2, _manager.CurrentRun.Rescued);

            yield return ReloadAndRideOn(30f);
            Assert.AreEqual(2, _manager.CutOffRun.RescueLeg);
            Assert.IsTrue(_manager.ContinueRun());
            yield return Frames(5);
            RescueRun run = RescueDirector.Instance.Run;
            Assert.AreEqual(2, run.Delivered);
            Assert.AreEqual(2, run.Leg.Index);
            Assert.AreEqual(RescueState.Searching, run.State);
            Assert.AreEqual(2, _manager.CurrentRun.Rescued, "not wiped by the director's first frame");
            Assert.AreEqual(2600, _manager.CurrentRun.RescueScore);
            Assert.IsFalse(_manager.CurrentRun.Towing);
        }

        [UnityTest]
        public IEnumerator APatientHurt_IsWrittenDownAsTheEnd_AtOnce()
        {
            yield return LoadPage(30f);
            _manager.StartRun(GameMode.Rescue);
            yield return RideAt(1000.0);
            RescueRun run = RescueDirector.Instance.Run;
            typeof(RescueRun).GetProperty(nameof(RescueRun.State)).GetSetMethod(true).Invoke(run, new object[] { RescueState.Towing });
            _lastKept = null;
            Assert.IsTrue(_rider.GetComponent<CrashHandler>().Knockdown(_rider.transform.position + Vector3.back, 60f));
            Assert.AreEqual(RescueState.Hurt, run.State);
            Assert.IsNotNull(_lastKept, "written down in the same moment");
            Assert.IsTrue(_lastKept.Over);
            Assert.AreEqual(RunEndReason.PatientHurt, _lastKept.EndReason);

            // The page closes before the results: there is nothing to ride on
            yield return ClosePage();
            yield return LoadPage(30f);
            Assert.IsNull(_manager.CutOffRun);
            Assert.IsFalse(_manager.ContinueRun());
        }

        [UnityTest]
        public IEnumerator DownACrevasse_TheRunIsWrittenDownAsLost()
        {
            yield return LoadPage(30f);
            _manager.StartRun(GameMode.Standard);
            yield return RideAt(1000.0);
            _manager.KeepRun();
            Assert.IsFalse(_lastKept.Over);

            // A real drop needs the glacier: the fall is begun as the watcher begins it
            var watcher = _rider.GetComponent<CrevasseWatcher>();
            Vector3 at = _rider.transform.position;
            _lastKept = null;
            typeof(CrevasseWatcher).GetMethod("BeginFall", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(watcher, new object[] { _terrain.Seed, _terrain.Features, at, at.y });
            Assert.IsTrue(watcher.IsFalling);
            Assert.IsNotNull(_lastKept, "written down in the same moment");
            Assert.IsTrue(_lastKept.Over);
            Assert.AreEqual(RunEndReason.Crevasse, _lastKept.EndReason);
        }

        #endregion
    }
}
