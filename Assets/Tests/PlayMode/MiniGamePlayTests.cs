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
using Shredsquatch.MiniGames;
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
    /// The lodge's games, from the rug and back, with the menus up (the darts stand for them all): a rider who slows down in
    /// the corner gets the card, and the run stands still from then on; the darts by keys, gamepad and finger; leaving, looking
    /// away, the pay; and the ride going on after 3, 2, 1. A level deck stands in for the hall; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class MiniGamePlayTests : InputTestFixture
    {
        private const int Seed = 42;
        private const string ProgressKey = "PlayerProgress";
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private Gamepad _pad;
        private GameManager _manager;
        private GameFlowUI _menus;
        private MiniGameDirector _director;
        private SasquatchAI _hunter;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private FirstPersonCamera _view;
        private MiniGamePlace _place;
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
            _place = LodgeGamePlace.At(Seed, 0, 0, MiniGameKind.Darts);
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

        #region The rug

        [UnityTest]
        public IEnumerator SlowingDownOnTheRug_BringsTheCard_AndTheRunStandsStill()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);

            Assert.AreNotEqual(MiniGameKind.None, _manager.AtGame);
            Assert.IsFalse(_manager.AtCurling);
            Assert.AreEqual(GameState.Paused, _manager.CurrentState);
            Assert.AreEqual(0f, Time.timeScale);
            yield return null;
            Assert.IsTrue(IsUp(MenuLayout.MiniPlay));
            Assert.IsFalse(IsUp(MenuLayout.PauseResume));
            Assert.IsFalse(IsUp(MenuLayout.MiniHeadline), "one layer at a time");
            Assert.IsTrue(_view.IsStaged, "the game has the camera");
            Assert.IsNotNull(_director.RootOf(MiniGameKind.Darts));

            RunStats run = _manager.CurrentRun;
            double seconds = run.RunSeconds;
            float distance = run.Distance;
            Vector3 rider = _rider.transform.position, hunter = _hunter.transform.position;
            yield return PressPlay();
            yield return Frames(90);
            Assert.AreEqual(seconds, run.RunSeconds);
            Assert.AreEqual(distance, run.Distance);
            Assert.AreEqual(0f, Vector3.Distance(rider, _rider.transform.position), 1e-3f);
            Assert.AreEqual(0f, Vector3.Distance(hunter, _hunter.transform.position), 1e-3f);
        }

        [UnityTest]
        public IEnumerator RidingOverItFast_StartsNothing()
        {
            yield return Ride(60f);
            yield return Frames(20);
            Assert.IsFalse(_director.IsPlaying, "too fast");
            Stand(0f);
            yield return Until(() => _director.IsPlaying);
        }

        [UnityTest]
        public IEnumerator RideOnFromTheCard_GoesOnFromTheRug_AndLeavesItOpenForTheNextTime()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return ClickUntil(MenuLayout.MiniRide, () => _director.Session.Phase == MiniGamePhase.Countdown);
            yield return Frames(2);
            Assert.IsTrue(IsUp(MenuLayout.MiniCount));
            Assert.IsFalse(_view.IsStaged, "the rider's own view is back");
            yield return Until(() => _manager.CurrentState == GameState.Playing);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_menus.IsMenuUp);
            Assert.AreEqual(MiniGameKind.None, _manager.AtGame);
            Assert.AreEqual(MiniGameDirector.LodgeRideOnKmh, _physics.CurrentSpeedKmh, 5f);
            Assert.IsTrue(_crash.IsInvincible, "a moment to find one's feet");

            Stand(0f);
            yield return Frames(20);
            Assert.IsFalse(_director.IsPlaying, "not again before they have been off it");

            _rider.transform.position = OnTheMat - new Vector3(0f, 0f, 60f);
            Physics.SyncTransforms();
            yield return Frames(2);
            Stand(0f);
            yield return Until(() => _director.IsPlaying);
        }

        [UnityTest]
        public IEnumerator BackToTheMenu_InTheMiddle_LeavesNothingBehind()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            yield return null;
            _manager.ReturnToMenu();
            yield return Frames(2);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(_director.IsPlaying);
            Assert.AreEqual(MiniGameKind.None, _manager.AtGame);
            Assert.IsFalse(_view.IsStaged);
            Assert.IsFalse(IsUp(MenuLayout.MiniHeadline));
        }

        #endregion

        #region Playing

        [UnityTest]
        public IEnumerator ByTheSpaceBar_ADartIsLeantAndThrown()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return new WaitForSecondsRealtime(0.6f);

            // SPACE is PLAY, and held on it throws nothing
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => _director.Session.Phase == MiniGamePhase.Play);
            FastForward(held: true);
            yield return Frames(10);
            Assert.AreEqual(0f, Darts.Held);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(3);
            Assert.AreEqual(0, Darts.Thrown);

            float x = Darts.AimX;
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(30);
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(2);
            Assert.Greater(Darts.AimX, x, "D leans it to the right");

            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => Darts.IsSteady);
            Assert.IsTrue(IsUp(MenuLayout.MiniNeedle));
            Assert.IsFalse(IsUp(MenuLayout.MiniScale), "the marshmallows' own");
            Assert.IsFalse(IsUp(MenuLayout.MiniArrowHigh));
            Assert.AreEqual(DartsText.LetGo, Node(MenuLayout.MiniHold).GetComponentInChildren<Text>().text);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => Darts.Thrown == 1);
        }

        [UnityTest]
        public IEnumerator ByTheGamepad_PlayThrowAndLeave()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Tap(_pad.buttonSouth);
            yield return Until(() => _director.Session.Phase == MiniGamePhase.Play);
            FastForward();
            yield return Frames(2);
            Press(_pad.buttonSouth, queueEventOnly: true);
            yield return Until(() => Darts.IsSteady);
            Release(_pad.buttonSouth, queueEventOnly: true);
            yield return Until(() => Darts.Thrown == 1);

            yield return Tap(_pad.buttonEast);
            Assert.IsTrue(_director.Session.Asking);
            Assert.IsTrue(IsUp(MenuLayout.MiniAsk));

            // KEEP PLAYING comes first, so a hasty press leaves nothing
            yield return Tap(_pad.buttonSouth);
            Assert.IsFalse(IsUp(MenuLayout.MiniAsk));
            Assert.AreEqual(MiniGamePhase.Play, _director.Session.Phase);
        }

        [UnityTest]
        public IEnumerator ByAFinger_ADragLeans_AndTheBigButtonDoesBoth()
        {
            ControlScheme.SetTouch(true);
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward();
            yield return Frames(3);

            float x = Darts.AimX;
            var finger = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(200f, 300f) };
            var pad = Node(MenuLayout.MiniPad).GetComponent<UiDraggable>();
            pad.OnPointerDown(finger);
            finger.position += new Vector2(Screen.height * 0.15f, 0f);
            pad.OnDrag(finger);
            pad.OnPointerUp(finger);
            yield return Frames(3);
            Assert.Greater(Darts.AimX, x + 0.05f);

            x = Darts.AimX;
            var hold = Node(MenuLayout.MiniHold).GetComponent<UiDraggable>();
            hold.OnPointerDown(finger);
            yield return Until(() => Darts.Held > 0.2f);
            finger.position -= new Vector2(Screen.height * 0.15f, 0f);
            hold.OnDrag(finger);
            yield return Frames(3);
            Assert.Less(Darts.AimX, x - 0.05f);
            hold.OnPointerUp(finger);
            yield return Until(() => Darts.Thrown == 1);
        }

        [UnityTest]
        public IEnumerator TheMarshmallows_SayWhatToDo_AndTheArrowsWork()
        {
            yield return Ride(0f, true);
            yield return Until(() => _director.IsPlaying);
            int picked = -1;
            for (int i = 0; i < _director.Session.Offered.Count; i++) if (_director.Session.Offered[i].Kind == MiniGameKind.Marshmallow) picked = i;
            Assert.GreaterOrEqual(picked, 0, "it is one of the corner's games");
            _director.Pick(picked);
            yield return PressPlay();
            var game = (ToastGame)_director.Session.Game;
            yield return Until(() => game.Phase == ToastPhase.Toast);
            yield return Frames(3);
            Assert.IsTrue(IsUp(MenuLayout.MiniScale));
            Assert.IsTrue(IsUp(MenuLayout.MiniPip + "7"));
            Assert.AreEqual(ToastText.HoldTheKey, Node(MenuLayout.MiniHeadline).GetComponent<Text>().text);
            Assert.Greater(Node(MenuLayout.MiniArrowHigh).localScale.x, 0f);
            Assert.Less(Node(MenuLayout.MiniArrowLow).localScale.x, 0f, "the left one is the same picture turned round");

            // D brings it nearer, let go it stands, and the button turns it
            float near = game.Near;
            Press(_keyboard.dKey, queueEventOnly: true);
            yield return Until(() => game.Near > near + 0.03f);      // real seconds: the game's own clock stands
            Release(_keyboard.dKey, queueEventOnly: true);
            yield return Frames(3);
            near = game.Near;
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => game.Angle > 0.2f);
            Assert.AreEqual(near, game.Near, 1e-5f);
            Assert.AreEqual(near, ((RectTransform)Node(MenuLayout.MiniNeedle)).anchorMin.x, 1e-4f);
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(3);

            // A finger on the left arrow brings it back
            var finger = new PointerEventData(EventSystem.current) { pointerId = 1, position = new Vector2(200f, 300f) };
            var arrow = Node(MenuLayout.MiniArrowLow).GetComponent<UiDraggable>();
            arrow.OnPointerDown(finger);
            yield return Until(() => game.Near < near - 0.03f);
            arrow.OnPointerUp(finger);
            yield return Frames(2);
            near = game.Near;
            yield return Frames(5);
            Assert.AreEqual(near, game.Near, 1e-5f);
        }

        [UnityTest]
        public IEnumerator LookingAway_ThrowsNothing_AndWaitsToBeToldToGoOn()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            yield return PressPlay();
            FastForward();
            yield return Frames(3);
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return Until(() => Darts.IsSteady);

            _director.LookAway();
            Release(_keyboard.spaceKey, queueEventOnly: true);
            yield return Frames(20);
            Assert.IsTrue(IsUp(MenuLayout.MiniWaitText));
            Assert.AreEqual(0, Darts.Thrown);

            yield return Tap(_keyboard.spaceKey);
            Assert.IsFalse(_director.Session.Waiting);
            Assert.AreEqual(0, Darts.Thrown);
        }

        [UnityTest]
        public IEnumerator PlayedToItsEnd_ItPaysOnce_AndIsNotOfferedAgain()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            RunStats run = _manager.CurrentRun;
            int coins = run.CoinsHeld, score = run.TrickScore;
            yield return PressPlay();
            FastForward(toTheEnd: true);
            MiniGameResult result = _director.Session.Game.Result;

            yield return Until(() => IsUp(MenuLayout.MiniDone));
            yield return Frames(30);
            Assert.AreEqual(coins + MiniGamePay.Coins(result.Outcome), run.CoinsHeld);
            Assert.GreaterOrEqual(run.TrickScore, score + MiniGamePay.Points(result.Outcome));
            Assert.AreEqual(MiniGameText.ScoreLine(result), Node(MenuLayout.MiniEndTitle).GetComponent<Text>().text);
            int paid = run.CoinsHeld;

            yield return ClickUntil(MenuLayout.MiniDone, () => _director.Session.Phase == MiniGamePhase.Countdown);
            yield return Until(() => _manager.CurrentState == GameState.Playing);
            Assert.AreEqual(paid, run.CoinsHeld);
            Assert.IsFalse(_manager.GameVisit.MayPlay(MiniGameKind.Darts, _place.Cycle, _place.Lane));
        }

        [UnityTest]
        public IEnumerator LeavingThePauseAfterTheLastDart_StillSaysItIsTheBestYet()
        {
            yield return Ride(0f);
            yield return Until(() => _director.IsPlaying);
            _manager.Progress.BestDarts = 0;
            yield return PressPlay();
            FastForward(toTheEnd: true);
            Assert.Greater(_director.Session.Game.Result.Score, 0);

            yield return Tap(_keyboard.escapeKey);
            Assert.AreEqual(MiniGamePhase.Result, _director.Session.Phase, "well before the pause was over");
            Assert.IsTrue(IsUp(MenuLayout.MiniDone));
            Assert.IsTrue(IsUp(MenuLayout.MiniEndBest));
        }

        #endregion

        #region Building

        private Vector3 OnTheMat => new Vector3(0.5f * (_place.MatFromX + _place.MatToX), 0.05f, (float)_place.MatFromZ + 3f);

        // A run with a rider put down on the mat at this speed, the menus and the Sasquatch behind
        private IEnumerator Ride(float kmh, bool allSets = false)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            int ground = LayerMask.NameToLayer("Ground");
            if (ground >= 0) deck.layer = ground;
            deck.transform.position = new Vector3(_place.X, -0.5f, (float)_place.MatFromZ);
            deck.transform.localScale = new Vector3(200f, 1f, 1600f);

            bool hadEvents = Object.FindAnyObjectByType<EventSystem>() != null;
            _manager = Make("GameManager").AddComponent<GameManager>();
            _menus = Make("GameFlowUI").AddComponent<GameFlowUI>();
            EventSystem events = hadEvents ? null : Object.FindAnyObjectByType<EventSystem>();
            if (events != null) _made.Add(events.gameObject);

            BuildRider();
            _hunter = Make("Sasquatch").AddComponent<SasquatchAI>();
            _hunter.SetPlayerReference(_rider.transform);
            _director = Make("MiniGameDirector").AddComponent<MiniGameDirector>();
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
            if (allSets)
            {
                // The corner's sets come one a look (half a second) while a rider is on the way down to them
                _rider.transform.position = OnTheMat - new Vector3(0f, 0f, 100f);
                Physics.SyncTransforms();
                yield return Frames(200);
            }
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
            _rider.transform.position = new Vector3(_place.X, 0.05f, 0f);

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

        private DartsGame Darts => (DartsGame)_director.Session.Game;

        // The game's own time let by at once, up to the player's own dart or to the end; what happened in it is heard in the next frame
        private void FastForward(bool held = false, bool toTheEnd = false)
        {
            Assert.IsInstanceOf<DartsGame>(_director.Session.Game);
            DartsGame game = Darts;
            for (int i = 0; i < 60 * 400 && !game.Over && (toTheEnd || !game.Aiming); i++)
            {
                game.Step(1f / 60f, new MiniGameInput { Button = held || toTheEnd && game.Aiming && game.Held < 0.6f });
            }
            Assert.IsTrue(toTheEnd ? game.Over : game.Aiming);
        }

        private IEnumerator PressPlay()
        {
            // The page takes no press in its first half second: the rider arrives with a thumb on the brake
            yield return ClickUntil(MenuLayout.MiniPlay, () => _director.Session.Phase == MiniGamePhase.Play);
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
