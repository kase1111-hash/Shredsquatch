using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Film;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Terrain;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The closing film in a scene built the way the game builds one: from the credits of a finish on Extreme
    /// to its reels, out to the results and into the next run, with everything it borrowed back in its place;
    /// again from the title; and never for anybody who has not finished there. Every frame is 1/30 s.
    /// </summary>
    [TestFixture]
    public class SasquatchFilmTests
    {
        private const float Frame = 1f / 30f;

        // The player's own: a finish here must not count as theirs
        private static readonly string[] Kept = { "PlayerProgress", "Achievements", "LocalLeaderboard", "RunTape" };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private HashSet<GameObject> _before;
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private CharacterController _controller;
        private PlayerController _player;
        private FirstPersonCamera _view;
        private Transform _camera;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CourseOrigin.Reset();
            _savedPrefs.Clear();
            foreach (string key in Kept)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
                PlayerPrefs.DeleteKey(key);
            }
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = true;
            ControlScheme.SetTouch(false);

            // The many systems a scene build starts may complain about what a test scene lacks
            LogAssert.ignoreFailingMessages = true;
            yield return Build();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CourseOrigin.Reset();
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return null;

            foreach (string key in Kept)
            {
                if (_savedPrefs.TryGetValue(key, out string kept)) PlayerPrefs.SetString(key, kept);
                else PlayerPrefs.DeleteKey(key);
            }
            PlayerPrefs.Save();
        }

        private IEnumerator Build()
        {
            _manager = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            SetField(_terrain, "_loadDistance", 300f);
            SetField(_terrain, "_unloadDistance", 700f);
            _terrain.SetSeed(42);

            _rider = new GameObject("Player") { tag = "Player" };
            _rider.transform.position = new Vector3(0f, _terrain.ModelledGroundHeight(0f, 0f) + 0.05f, 0f);
            _controller = _rider.AddComponent<CharacterController>();
            _controller.height = 1.8f;
            _controller.radius = 0.3f;
            _controller.center = new Vector3(0f, 0.9f, 0f);
            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera") { tag = "MainCamera" };
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _camera = eye.transform;
            _view = holder.AddComponent<FirstPersonCamera>();
            _rider.AddComponent<PlayerInput>();
            _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            _rider.AddComponent<RiderAnimator>();
            yield return null;

            var scene = new GameObject("SceneInitializer");
            scene.SetActive(false);
            SceneInitializer init = scene.AddComponent<SceneInitializer>();
            SetField(init, "_initializeSasquatch", false);
            scene.SetActive(true);
            yield return null;
            yield return null;
        }

        #region Getting there

        // A run ended by the coffee, which is followed by its credits
        private IEnumerator Finish(Difficulty difficulty)
        {
            _manager.StartRun(GameMode.Standard, difficulty);
            for (int i = 0; i < 5; i++) yield return null;
            _manager.EndRun(RunEndReason.Coffee);
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.CreditsRoll), "the credits first");
        }

        private static IEnumerator LeaveTheCredits()
        {
            yield return new WaitForSecondsRealtime(1.3f);
            Click(MenuLayout.CreditsSkip);
            yield return new WaitForSecondsRealtime(0.5f);
            Click(MenuLayout.CreditsSkip);
            yield return null;
        }

        private static IEnumerator UntilReel(int reel)
        {
            for (int i = 0; i < 60 * 120; i++)
            {
                SasquatchFilmDirector film = SasquatchFilmDirector.Instance;
                Assert.IsNotNull(film, "it is still on");
                if (film.Reels >= reel && film.IsRolling) yield break;
                yield return null;
            }
            Assert.Fail("reel " + reel + " never began");
        }

        #endregion

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator AFinishOnExtreme_IsFollowedByIt_AndTheNextRunFindsEverythingInItsPlace()
        {
            _manager.StartRun(GameMode.Standard, Difficulty.Extreme);
            yield return null;
            _manager.EndRun(RunEndReason.Quit);
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(IsUp(MenuLayout.TitleEncore), "nobody is told");
            var shown = new List<Renderer>();
            foreach (Renderer part in _rider.GetComponentsInChildren<Renderer>(true)) if (!part.forceRenderingOff) shown.Add(part);
            Assert.Greater(shown.Count, 5, "the rider is dressed");

            int recorded = 0, over = 0;
            _manager.OnRunRecorded += () => recorded++;
            _manager.OnGameOver += () => over++;
            yield return Finish(Difficulty.Extreme);
            float run = _manager.CurrentRun.Distance, best = _manager.Progress.BestDistance;
            yield return LeaveTheCredits();

            Assert.AreEqual(GameState.Film, _manager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.FilmLeave));
            Assert.AreEqual(1f, SasquatchFilmDirector.Instance.Card, "white, until there is something to see");
            yield return UntilReel(1);

            // They ride, down the hill, on the snow, with the camera on them and the rider out of sight
            SasquatchFilmDirector film = SasquatchFilmDirector.Instance;
            AssertDrawable(film);
            double from = CourseOrigin.CourseZ(film.Feet.z);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.Greater(CourseOrigin.CourseZ(film.Feet.z) - from, 20.0);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(film.Feet.x, film.Feet.z, out float snow));
            Assert.That(film.Feet.y - snow, Is.InRange(-0.3f, 6f));
            Assert.IsTrue(_view.IsStaged);
            Assert.Less(Vector3.Distance(_camera.position, film.Feet), 25f);
            Assert.IsNotNull(EnvironmentController.Instance.DayKm);
            Assert.IsFalse(_controller.enabled);
            foreach (Renderer part in _rider.GetComponentsInChildren<Renderer>(true)) Assert.IsTrue(part.forceRenderingOff, part.name);

            // What shines on the mountain goes by the film's hour, not by the run's
            TownBuilder.SetGlow(1f);
            for (float until = Time.unscaledTime + TownTraffic.GlowInterval + 0.2f; Time.unscaledTime < until;) yield return null;
            Assert.AreEqual(Shredsquatch.Art.TownArt.GlowAt(EnvironmentController.Instance.DayKm.Value), TownBuilder.GlowLevel, 0.03f);

            // Out of its own eyes, and back
            Click(MenuLayout.FilmView);
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsTrue(film.FirstPerson);
            Assert.Less(Vector3.Distance(_camera.position, film.Feet), 4.5f);
            Click(MenuLayout.FilmView);

            // Two more places on the mountain
            yield return UntilReel(3);
            Assert.AreEqual(run, _manager.CurrentRun.Distance, "the run that ended is left alone");
            Assert.AreEqual(best, _manager.Progress.BestDistance);
            Assert.AreEqual(1, recorded);
            Assert.AreEqual(1, over);

            Click(MenuLayout.FilmLeave);
            yield return null;
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.OverAgain), "the results, and not the credits again");
            Assert.IsFalse(IsUp(MenuLayout.CreditsRoll));
            Assert.AreEqual(1, over, "which are not announced again");
            AssertRestored(shown);

            _manager.StartRun(GameMode.Standard, Difficulty.Normal);
            yield return null;
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ);
            Assert.AreEqual(1f, Time.timeScale);
            Vector3 feet = _rider.transform.position;
            Assert.Less(Vector3.Distance(_player.SpawnPosition, feet), 1f, "on the start line");
            Assert.IsTrue(_terrain.TryGetGroundHeight(feet.x, feet.z, out _), "with snow under it");
            Assert.Less(_manager.CurrentRun.Distance, 0.01f);
            AssertRestored(shown);
        }

        // Unity's complaint about a mesh with a corner nowhere goes unheard here: failing messages are let by
        private static void AssertDrawable(SasquatchFilmDirector film)
        {
            MeshFilter[] shapes = film.GetComponentsInChildren<MeshFilter>(true);
            Assert.Greater(shapes.Length, 10, "they are dressed");
            foreach (MeshFilter shape in shapes)
            {
                if (shape.sharedMesh == null) continue;
                Bounds bounds = shape.sharedMesh.bounds;
                Vector3 min = bounds.min, max = bounds.max;
                Assert.IsTrue(float.IsFinite(min.x + min.y + min.z) && float.IsFinite(max.x + max.y + max.z), shape.sharedMesh.name);
            }
        }

        // Nothing of it is left, and what it had is back
        private void AssertRestored(List<Renderer> shown)
        {
            Assert.IsNull(SasquatchFilmDirector.Instance);
            Assert.IsTrue(Object.FindObjectOfType<SasquatchFilmDirector>() == null);
            Assert.IsNull(EnvironmentController.Instance.DayKm);
            Assert.IsFalse(_view.IsStaged);
            Assert.IsTrue(_controller.enabled);
            foreach (Renderer part in shown) if (part != null) Assert.IsFalse(part.forceRenderingOff, part.name);
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator AFinishAnywhereElse_GoesToTheResults_AndShowsNoButton()
        {
            yield return Finish(Difficulty.Hard);
            yield return LeaveTheCredits();
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.OverAgain));
            Assert.IsNull(SasquatchFilmDirector.Instance);
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(IsUp(MenuLayout.TitleEncore));
        }

        [UnityTest]
        [Timeout(600000)]
        public IEnumerator WhoHasSeenIt_CanSeeItAgain_FromTheTitle_AndBack()
        {
            _manager.Progress.BeatenExtreme = true;
            _manager.StartRun(GameMode.Standard, Difficulty.Normal);
            yield return null;
            _manager.EndRun(RunEndReason.Quit);
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.TitleEncore));
            Vector3 start = _rider.transform.position;

            Click(MenuLayout.TitleEncore);
            Assert.AreEqual(GameState.Film, _manager.CurrentState);

            // The first card may stay longer than the line at the foot does: that wait begins with the picture
            var foot = Node(MenuLayout.FilmFoot).GetComponent<CanvasGroup>();
            yield return new WaitForSecondsRealtime(5f);
            for (int i = 0; i < 60 * 120 && SasquatchFilmDirector.Instance.Card >= 0.5f; i++) yield return null;
            yield return null;
            Assert.Less(SasquatchFilmDirector.Instance.Card, 0.5f, "the card has lifted");
            Assert.Greater(foot.alpha, 0.9f, "and the line of controls can be read over the picture");
            yield return UntilReel(1);

            // A hitch, or a tab that was out of sight, only makes them later
            Vector3 feet = SasquatchFilmDirector.Instance.Feet;
            Time.captureDeltaTime = 5f;
            yield return null;
            yield return null;
            Time.captureDeltaTime = Frame;
            if (SasquatchFilmDirector.Instance.Reels == 1) Assert.Less(Vector3.Distance(feet, SasquatchFilmDirector.Instance.Feet), 8f);

            yield return new WaitForSecondsRealtime(1f);
            Click(MenuLayout.FilmLeave);
            yield return null;
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            Assert.IsTrue(IsUp(MenuLayout.TitleEncore));
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ);
            Assert.Less(Vector3.Distance(start, _rider.transform.position), 0.5f, "the title is over the start line again");
            AssertRestored(new List<Renderer>());
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator ItsState_IsOnlyEnteredFromTheTwoPages_AndARecoveryLeavesIt()
        {
            _manager.StartRun(GameMode.Standard, Difficulty.Normal);
            yield return null;
            Assert.IsFalse(SasquatchFilmDirector.Play(_manager), "not in the middle of a run");
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.IsNull(SasquatchFilmDirector.Instance, "with nothing left behind");
            _manager.EndFilm();
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);

            _manager.ReturnToMenu();
            Assert.IsTrue(SasquatchFilmDirector.Play(_manager));
            yield return UntilReel(1);
            _manager.AttemptRecovery();
            yield return null;
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            AssertRestored(new List<Renderer>());
        }

        #region Hands and eyes

        private static void Click(string id)
        {
            UiClickable clickable = Node(id).GetComponent<UiClickable>();
            Assert.IsNotNull(clickable, id + " takes clicks");
            clickable.OnPointerClick(new PointerEventData(EventSystem.current));
        }

        private static bool IsUp(string id) => Node(id).gameObject.activeInHierarchy;

        private static Transform Node(string id)
        {
            GameObject canvas = GameObject.Find("Menu Canvas");
            Assert.IsNotNull(canvas, "the menus' canvas");
            foreach (Transform node in canvas.GetComponentsInChildren<Transform>(true))
            {
                if (node.name == id) return node;
            }
            Assert.Fail(id + " is not on any page");
            return null;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + "." + name);
            field.SetValue(target, value);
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

        #endregion
    }
}
