using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Lake.Curling;
using Shredsquatch.Player;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The curling, from the mat and back, with the menus up: a rider who slows down on the mat gets the card, and the
    /// run stands still from then on (its clock, its distance, the rider, the Sasquatch); the game by keys, gamepad and
    /// finger; leaving it, looking away from it, the pay; and the ride going on from the mat after 3, 2, 1. A level
    /// deck stands in for the lake; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class CurlingPlayTests : InputTestFixture
    {
        private const int Seed = 42;
        private const string ProgressKey = "PlayerProgress";
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private Gamepad _pad;
        private GameManager _manager;
        private GameFlowUI _menus;
        private CurlingDirector _director;
        private SasquatchAI _hunter;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private FirstPersonCamera _view;
        private LakeArea _apron, _sheet;
        private float _savedCaptureDeltaTime;
        private string _savedProgress;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedProgress = PlayerPrefs.HasKey(ProgressKey) ? PlayerPrefs.GetString(ProgressKey) : null;
            Assert.IsTrue(CurlingRink.TryPlace(Seed, 0, 0, out _apron, out _sheet));
        }

        [TearDown]
        public override void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--) if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
            Time.timeScale = 1f;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            ControlScheme.SetTouch(false);
            if (_savedProgress != null) PlayerPrefs.SetString(ProgressKey, _savedProgress);
            else PlayerPrefs.DeleteKey(ProgressKey);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            base.TearDown();
        }

        #region The mat

        [UnityTest]
        public IEnumerator SlowingDownOnTheMat_BringsTheCard_NotThePausePage()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);

            Assert.IsTrue(_manager.AtCurling);
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(IsUp(MenuLayout.CurlPlay));
            Assert.IsFalse(IsUp(MenuLayout.PauseResume));
            Assert.IsFalse(IsUp(MenuLayout.CurlHeadline), "one layer at a time");
            yield return null;
            Assert.IsTrue(_view.IsStaged, "the curling has the camera");
        }

        [UnityTest]
        public IEnumerator RidingOverItFast_OrWithASkierOnTheSled_StartsNothing()
        {
            yield return Ride(60f);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.IsFalse(_director.IsPlaying, "too fast");

            _manager.CurrentRun.Towing = true;
            Stand(0f);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsFalse(_director.IsPlaying, "home first");

            _manager.CurrentRun.Towing = false;
            Stand(0f);
            yield return Until(() => _director.IsPlaying);
        }

        #endregion

        #region The run stands still, and goes on

        [UnityTest]
        public IEnumerator TheRunStandsStill_AndGoesOnFromTheMat()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return null;

            RunStats run = _manager.CurrentRun;
            double seconds = run.RunSeconds;
            float distance = run.Distance, score = run.TrickScore;
            Vector3 rider = _rider.transform.position, hunter = _hunter.transform.position;
            Assert.IsTrue(_hunter.IsActive);

            yield return PressPlay();
            FastForward(CurlingPhase.Aim);
            for (int i = 0; i < 90; i++) yield return null;
            Assert.AreEqual(seconds, run.RunSeconds, "the clock");
            Assert.AreEqual(distance, run.Distance, "the distance");
            Assert.AreEqual(score, run.TrickScore, "nothing earned yet");
            Assert.AreEqual(0f, Vector3.Distance(rider, _rider.transform.position), 1e-3f, "the rider");
            Assert.AreEqual(0f, Vector3.Distance(hunter, _hunter.transform.position), 1e-3f, "the Sasquatch");
            Assert.AreEqual(0f, Time.timeScale);

            // Enough: asked once, then 3, 2, 1 over the rider's own view, still paused
            Click(MenuLayout.CurlLeave);
            yield return Until(() => IsUp(MenuLayout.CurlGo));
            Click(MenuLayout.CurlGo);
            yield return Until(() => IsUp(MenuLayout.CurlCount));
            yield return Frames(2);
            Assert.IsFalse(_view.IsStaged, "the rider's own view is back");
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            Assert.AreEqual(seconds, run.RunSeconds);

            yield return Until(() => _manager.CurrentState == GameState.Playing);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_menus.IsMenuUp);
            Assert.IsFalse(_manager.AtCurling);
            Assert.IsFalse(_director.IsPlaying);
            Assert.AreEqual(CurlingDirector.RideOnKmh, _physics.CurrentSpeedKmh, 5f);
            Assert.IsTrue(_crash.IsInvincible, "a moment to find one's feet");
            float least = ChaseTuning.For(_manager.CurrentDifficulty).LodgeMinGap;
            Assert.GreaterOrEqual(_rider.transform.position.z - _hunter.transform.position.z, least - 3f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, _rider.transform.eulerAngles.y)), 5f, "straight down the lake");

            // Nothing was paid, and still this lake's game was played: the Keeper's stone was thrown
            Assert.AreEqual(0, run.CurlingGames);
            Stand(0f);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsFalse(_director.IsPlaying);
        }

        [UnityTest]
        public IEnumerator RideOnFromTheCard_LeavesTheMatOpen_ForTheNextTime()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return ClickUntil(MenuLayout.CurlRide, () => _director.Game.Phase == CurlingPhase.Countdown);
            yield return Until(() => _manager.CurrentState == GameState.Playing);

            // Not again before they have been off it
            Stand(0f);
            for (int i = 0; i < 20; i++) yield return null;
            Assert.IsFalse(_director.IsPlaying);

            _rider.transform.position = OnTheMat - new Vector3(0f, 0f, 60f);
            Physics.SyncTransforms();
            yield return null;
            yield return null;
            Stand(0f);
            yield return Until(() => _director.IsPlaying);
        }

        [UnityTest]
        public IEnumerator BackToTheMenu_InTheMiddle_LeavesNothingBehind()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward(CurlingPhase.Aim);
            yield return null;

            _manager.ReturnToMenu();
            yield return null;
            yield return null;
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_director.IsPlaying);
            Assert.IsFalse(_manager.AtCurling);
            Assert.IsFalse(_view.IsStaged);
            Assert.IsFalse(IsUp(MenuLayout.CurlHeadline));
        }

        #endregion

        #region Playing

        [UnityTest]
        public IEnumerator ByTheSpaceBar_AStoneIsThrownAndSwept_AndNobodyJumps()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return new WaitForSecondsRealtime(0.6f);

            // SPACE is PLAY, and held on it is nothing else
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.KeeperReady);
            yield return Frames(3);
            FastForward(CurlingPhase.Aim, held: true);
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(CurlingPhase.Aim, _director.Game.Phase);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(3);

            float aim = _director.Game.Aim;
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(20);
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(2);
            Assert.Greater(_director.Game.Aim, aim, "D points to the right");

            int curl = _director.Game.Curl;
            Press(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(2);
            Release(_keyboard.wKey, queueEventOnly: true);
            yield return Frames(2);
            Assert.AreEqual(-curl, _director.Game.Curl);

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Weight && _director.Game.Bar > 0.4f);
            Assert.IsTrue(IsUp(MenuLayout.CurlNeedle));
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Slide);

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Game.Sweeping);
            Assert.AreEqual(CurlingText.Sweeping, Node(MenuLayout.CurlHold).GetComponentInChildren<Text>().text);

            // ...and SPACE held right into the ride is no jump
            _manager.CurrentRun.Towing = false;
            _director.Game.Leave();
            _director.Game.Answer(true);
            yield return Until(() => _manager.CurrentState == GameState.Playing);
            float y = _rider.transform.position.y;
            Release(_keyboard.spaceKey, queueEventOnly: true);
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                Assert.Less(_rider.transform.position.y, y + 0.3f, "no jump");
            }
        }

        [UnityTest]
        public IEnumerator Esc_AsksFirst_AndEscAgainGoesOn()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward(CurlingPhase.Aim);
            yield return Frames(2);

            yield return Tap(_keyboard.escapeKey);
            Assert.IsTrue(IsUp(MenuLayout.CurlAsk));
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            yield return Tap(_keyboard.escapeKey);
            Assert.IsFalse(IsUp(MenuLayout.CurlAsk));
            Assert.IsTrue(_director.IsPlaying);

            // KEEP PLAYING comes first, so a hasty SPACE leaves nothing
            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.spaceKey);
            Assert.IsFalse(IsUp(MenuLayout.CurlAsk));
            Assert.AreEqual(CurlingPhase.Aim, _director.Game.Phase);

            yield return Tap(_keyboard.escapeKey);
            yield return Tap(_keyboard.dKey);
            yield return Tap(_keyboard.enterKey);
            Assert.AreEqual(CurlingPhase.Countdown, _director.Game.Phase);
        }

        [UnityTest]
        public IEnumerator ByTheGamepad_PlayThrowAndLeave()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Tap(_pad.buttonSouth);
            FastForward(CurlingPhase.Aim);
            yield return Frames(2);

            Press(_pad.leftShoulder, queueEventOnly: true);
            yield return Frames(2);
            Assert.AreEqual(-1, _director.Game.Curl);
            Release(_pad.leftShoulder, queueEventOnly: true);
            Press(_pad.buttonSouth, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Weight && _director.Game.Bar > 0.4f);
            Release(_pad.buttonSouth, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Slide);
            yield return Tap(_pad.buttonEast);
            Assert.IsTrue(_director.Game.Asking);
        }

        [UnityTest]
        public IEnumerator ByAFinger_TheBigButtonThrows_AndADragPoints()
        {
            ControlScheme.SetTouch(true);
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward(CurlingPhase.Aim);
            yield return Frames(3);

            float aim = _director.Game.Aim;
            var pad = Node(MenuLayout.CurlPad).GetComponent<UiDraggable>();
            var finger = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(200f, 300f) };
            pad.OnPointerDown(finger);
            finger.position += new Vector2(Screen.width * 0.05f, 0f);
            pad.OnDrag(finger);
            pad.OnPointerUp(finger);
            Assert.Greater(_director.Game.Aim, aim);

            var hold = Node(MenuLayout.CurlHold).GetComponent<UiDraggable>();
            hold.OnPointerDown(finger);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Weight && _director.Game.Bar > 0.4f);
            hold.OnPointerUp(finger);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Slide);
            Assert.AreEqual(2, _director.Game.Sim.Thrown);
        }

        [UnityTest]
        public IEnumerator LookingAway_ThrowsNothing_AndWaitsToBeToldToGoOn()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward(CurlingPhase.Aim);
            yield return Frames(3);
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Game.Phase == CurlingPhase.Weight && _director.Game.Bar > 0.3f);

            _director.LookAway();
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(20);
            Assert.IsTrue(IsUp(MenuLayout.CurlWaitText));
            Assert.AreEqual(1, _director.Game.Sim.Thrown, "nothing thrown");

            yield return Tap(_keyboard.spaceKey);
            Assert.IsFalse(_director.Game.Waiting);
            Assert.AreEqual(CurlingPhase.Aim, _director.Game.Phase);
        }

        [UnityTest]
        public IEnumerator LookingAwayInTheCountdown_TheRunWaitsToo()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward(CurlingPhase.Result);
            _director.Game.Leave();
            Assert.AreEqual(CurlingPhase.Countdown, _director.Game.Phase);
            yield return Frames(3);

            _director.LookAway();
            yield return new WaitForSecondsRealtime(3.5f);
            Assert.IsTrue(_manager.AtCurling, "not while nobody looks");
            Assert.AreEqual(CurlingPhase.Countdown, _director.Game.Phase);

            yield return Tap(_keyboard.spaceKey);
            yield return Until(() => _manager.CurrentState == GameState.Playing);
        }

        [UnityTest]
        public IEnumerator PlayedToItsEnd_ItPaysOnce_AndSaysSo()
        {
            int told = 0;
            yield return Ride(0f);
            _manager.OnCurlingFinished += _ => told++;
            yield return Until(() => _director.IsPlaying);
            RunStats run = _manager.CurrentRun;
            int coins = run.CoinsHeld, score = run.TrickScore;
            yield return PressPlay();
            FastForward(CurlingPhase.Result);
            CurlingResult result = _director.Game.Score.Result;

            yield return Until(() => IsUp(MenuLayout.CurlDone));
            yield return Frames(30);
            Assert.AreEqual(1, told);
            Assert.AreEqual(1, run.CurlingGames);
            Assert.AreEqual(result == CurlingResult.Won ? 1 : 0, run.CurlingWins);
            Assert.AreEqual(coins + CurlingPay.Coins(result), run.CoinsHeld);
            Assert.GreaterOrEqual(run.TrickScore, score + CurlingPay.Points(result));
            Assert.AreEqual(CurlingText.PayLine(result), Node(MenuLayout.CurlEndText).GetComponent<Text>().text);

            yield return ClickUntil(MenuLayout.CurlDone, () => _director.Game.Phase == CurlingPhase.Countdown);
            yield return Until(() => _manager.CurrentState == GameState.Playing);
            Assert.AreEqual(1, told);
        }

        #endregion

        #region Building

        private Vector3 OnTheMat => new Vector3((float)_apron.CentreX, 0.05f, (float)_sheet.StartZ + CurlingSet.MatFrom + 1f);

        // A run with a rider put down on the mat at this speed, the menus and the Sasquatch behind
        private IEnumerator Ride(float kmh)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) deck.layer = ground;
            deck.transform.position = new Vector3((float)_apron.CentreX, -0.5f, (float)_sheet.StartZ);
            deck.transform.localScale = new Vector3(200f, 1f, 1600f);

            bool hadEvents = Object.FindAnyObjectByType<EventSystem>() != null;
            _manager = Make("GameManager").AddComponent<GameManager>();
            _menus = Make("GameFlowUI").AddComponent<GameFlowUI>();
            EventSystem events = hadEvents ? null : Object.FindAnyObjectByType<EventSystem>();
            if (events != null) _made.Add(events.gameObject);

            BuildRider();
            _hunter = Make("Sasquatch").AddComponent<SasquatchAI>();
            _hunter.SetPlayerReference(_rider.transform);
            _director = Make("CurlingDirector").AddComponent<CurlingDirector>();
            _director.SetWorld(Seed, Settings, Level);
            _director.SetPlayer(_rider);
            _manager.SetPlayerReference(_rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            yield return null;

            // A good way above the mat until the Sasquatch is out, then on it
            _rider.transform.position = OnTheMat - new Vector3(0f, 0f, 300f);
            Physics.SyncTransforms();
            yield return Until(() => _hunter.IsActive);
            Stand(kmh);
            yield return null;
        }

        private void Stand(float kmh)
        {
            _rider.transform.SetPositionAndRotation(OnTheMat - new Vector3(0f, 0f, kmh > 0f ? 8f : 0f), Quaternion.identity);
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(kmh, 0f);
        }

        private void BuildRider()
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.transform.position = new Vector3((float)_apron.CentreX, 0.05f, 0f);

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera") { tag = "MainCamera" };
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _view = holder.AddComponent<FirstPersonCamera>();

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
        }

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static bool Level(double x, double z, out double y)
        {
            y = 0;
            return true;
        }

        // The game's own time let by at once; what happened in it is heard in the next frame
        // held: the big button is down all the while
        private void FastForward(CurlingPhase to, bool held = false)
        {
            CurlingGame game = _director.Game;
            for (int i = 0; i < 60 * 400 && game.Phase != to; i++)
            {
                bool hold = held || to == CurlingPhase.Result && (game.Phase == CurlingPhase.Aim && game.InPhase > 0.2f
                    || game.Phase == CurlingPhase.Weight && game.Bar < CurlingBar.Middle);
                game.Advance(1f / 60f, 0f, hold);
            }
            Assert.AreEqual(to, game.Phase);
        }

        private IEnumerator PressPlay()
        {
            // The page takes no press in its first half second: the rider arrives with a thumb on the brake
            yield return ClickUntil(MenuLayout.CurlPlay, () => _director.Game.Phase == CurlingPhase.KeeperReady);
        }

        private IEnumerator ClickUntil(string id, System.Func<bool> done)
        {
            yield return Until(() =>
            {
                if (!done()) Click(id);
                return done();
            });
        }

        private IEnumerator Tap(ButtonControl button)
        {
            Press(button, queueEventOnly: true);
            yield return Frames(2);
            Release(button, queueEventOnly: true);
            yield return Frames(2);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            float until = Time.realtimeSinceStartup + 20f;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            Assert.IsTrue(condition(), "within 20 seconds");
        }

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

        #endregion
    }
}
