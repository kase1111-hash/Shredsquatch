using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.UI;
using Shredsquatch.UI.Layout;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A ski rescue ridden on real snow by a rider built in code: the hurt skier is put up ahead under the
    /// smoke, riding past hooks the sled on, it follows, it is brought over the line, and a wreck with it
    /// on ends the run with how far short it was. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class RescueModeTests
    {
        private const float StartZ = 40f;
        private static readonly string[] Kept = { "PlayerProgress", "Achievements", "LocalLeaderboard", "RunTape" };

        private readonly List<Object> _made = new List<Object>();
        private readonly List<RescueNews> _news = new List<RescueNews>();
        private readonly List<string> _said = new List<string>();
        private readonly string[] _saved = new string[Kept.Length];
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private PlayerController _player;
        private CourseOriginShifter _shifter;
        private FirstPersonCamera _view;
        private RescueDirector _rescue;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CourseOrigin.Reset();
            for (int i = 0; i < Kept.Length; i++)
            {
                _saved[i] = PlayerPrefs.HasKey(Kept[i]) ? PlayerPrefs.GetString(Kept[i]) : null;
                PlayerPrefs.DeleteKey(Kept[i]);
            }
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;
            _news.Clear();
            _said.Clear();
            RescueEvents.OnNews += Hear;
            ToyEvents.Shouted += Listen;

            _manager = Make("GameManager").AddComponent<GameManager>();
            yield return null;
            _rider = Make("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            SetField(_terrain, "_loadDistance", 300f);
            SetField(_terrain, "_unloadDistance", 700f);
            _terrain.SetSeed(42);
            _terrain.Features.Enabled = false;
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
            _crash = _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            _manager.SetPlayerReference(_rider.transform);

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera") { tag = "MainCamera" };
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _view = holder.AddComponent<FirstPersonCamera>();

            _shifter = Make("CourseOriginShifter").AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            Make("HUD").AddComponent<HUDController>();
            bool hadEventSystem = Object.FindAnyObjectByType<EventSystem>() != null;
            Make("GameFlowUI").AddComponent<GameFlowUI>();
            EventSystem events = hadEventSystem ? null : Object.FindAnyObjectByType<EventSystem>();
            if (events != null) _made.Add(events.gameObject);
            _rescue = Make("GameModes").AddComponent<RescueDirector>();
            _rescue.SetPlayer(_rider);
            _rescue.SetTerrain(_terrain);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            RescueEvents.OnNews -= Hear;
            ToyEvents.Shouted -= Listen;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            GameSettings.ThirdPerson = _savedThirdPerson;
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.Destroy(_made[i]);
            }
            _made.Clear();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return null;
            CourseOrigin.Reset();
            for (int i = 0; i < Kept.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Kept[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Kept[i]);
            }
            PlayerPrefs.Save();
        }

        private void Hear(RescueNews news) => _news.Add(news);

        private void Listen(ShoutInfo shout) => _said.Add(shout.Text);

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

        private bool Heard(RescueMoment moment) => _news.Exists(n => n.Moment == moment);

        private double RiderZ => CourseOrigin.CourseZ(_rider.transform.position.z);

        private IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        // Stand the rider on the snow at a place, facing down the hill, riding at some speed (m/s)
        private void Stand(float x, double courseZ, float speed)
        {
            float z = CourseOrigin.WorldZ(courseZ);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ground), "loaded snow at " + courseZ);
            _player.StartFrom(new Vector3(x, ground + 0.1f, z), Quaternion.identity);
            if (speed > 0f) _physics.ApplyBoost(speed);
        }

        // Into the mode, down to where the first skier is, and wait for them to be put up
        private IEnumerator FindSkier(Difficulty difficulty = Difficulty.Normal)
        {
            _manager.StartRun(GameMode.Rescue, difficulty);
            yield return null;
            Assert.IsTrue(_rescue.IsOn);
            _shifter.MoveCourseTo(RescuePlan.Leg(0).PickupZ - 110.0);
            for (int i = 0; i < 90 && !_rescue.Run.Placed; i++) yield return null;
            Assert.IsTrue(_rescue.Run.Placed, "a skier waits ahead");
        }

        // Past the skier, two metres to one side, until the sled is on
        private IEnumerator PickUp(Difficulty difficulty = Difficulty.Normal)
        {
            yield return FindSkier(difficulty);
            Stand((float)_rescue.Run.SiteX + 2.5f, _rescue.Run.SiteZ - 25.0, 14f);
            for (int i = 0; i < 240 && _rescue.Run.State == RescueState.Searching; i++) yield return null;
            Assert.AreEqual(RescueState.Towing, _rescue.Run.State, "ridden by within six metres");
        }

        [UnityTest]
        public IEnumerator AHurtSkier_WaitsUnderTheSmoke_WithThePatrolBeside()
        {
            yield return FindSkier();
            RescueRun run = _rescue.Run;
            Assert.IsTrue(Heard(RescueMoment.Placed));
            Assert.Greater(Mathf.Abs(_rescue.SkierAside), RescueRun.PickupReach, "beside the rider's line, not on it");
            Assert.IsTrue(_rescue.Sled.IsVisible);
            Assert.IsTrue(_rescue.Site.IsVisible);
            Assert.IsTrue(_rescue.Smoke.IsBurning);
            Assert.IsTrue(_rescue.Patroller.IsVisible);
            Assert.IsFalse(_rescue.Sled.RopeShown);

            Vector3 sled = _rescue.Sled.Root.position;
            Assert.AreEqual(run.SiteX, sled.x, 0.01);
            Assert.AreEqual(run.SiteZ, CourseOrigin.CourseZ(sled.z), 0.05);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(sled.x, sled.z, out float snow));
            Assert.AreEqual(snow, sled.y, 0.35f, "on the snow");
            Assert.Less((_rescue.Patroller.Root.position - sled).magnitude, 3f);

            // The HUD says how far and which way
            yield return Frames(20);
            StringAssert.StartsWith("SKIER ", TextOf(HudLayout.ModeLabel));
            string side = _rescue.SkierAside > 0f ? HudLayout.HazardRight : HudLayout.HazardLeft;
            Assert.IsTrue(Node(side).gameObject.activeInHierarchy, "an arrow to their side");
            Assert.AreEqual("FIRST RESCUE", TextOf(HudLayout.Best));
        }

        [UnityTest]
        public IEnumerator RidingPast_HooksTheSledOn_AndItFollows()
        {
            yield return PickUp();
            Assert.IsTrue(Heard(RescueMoment.PickedUp));
            Assert.AreEqual(RescueText.Title(_news[_news.Count - 1]), TextOf(HudLayout.Announce));
            Assert.Less(_physics.GetSpeedScale(SpeedSource.Tow), 1f);
            Assert.IsTrue(_view.ShowsChase, "the view goes back to where the sled is seen");
            Assert.IsFalse(GameSettings.ThirdPerson, "and the saved view stays what it was");
            Assert.IsTrue(_manager.CurrentRun.Towing);
            Assert.IsNotEmpty(_said);

            yield return Frames(120);
            Vector3 sled = _rescue.Sled.Root.position;
            Vector3 off = sled - _rider.transform.position;
            Assert.That(off.magnitude, Is.InRange(3.8f, 5.6f), "on its rope");
            Assert.Less(off.z, -3f, "behind");
            Assert.IsTrue(_rescue.Sled.RopeShown);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(sled.x, sled.z, out float snow));
            Assert.That(sled.y - snow, Is.InRange(-0.15f, 0.4f), "on the snow");

            StringAssert.StartsWith("LODGE ", TextOf(HudLayout.ModeLabel));
            Assert.IsTrue(Node(HudLayout.BearPanel).gameObject.activeInHierarchy, "the way ridden");
            Assert.AreEqual(RescueText.TowRow, TextOf(HudLayout.BearLabel));
            Assert.AreEqual(_rescue.Run.MetresToGo, _manager.CurrentRun.RescueMetresLeft, 0.01);
        }

        [UnityTest]
        public IEnumerator WithTheSledOn_TheViewPickedOnTheDisplayPage_Counts()
        {
            yield return PickUp();
            Assert.IsTrue(_view.ThirdPerson, "the chase view came up by itself");

            GameSettings.ShowFps = !GameSettings.ShowFps;
            GameSettings.ShowFps = !GameSettings.ShowFps;
            Assert.IsTrue(_view.ThirdPerson, "another setting leaves it");

            GameSettings.ThirdPerson = true;
            Assert.IsTrue(_view.ThirdPerson);
            GameSettings.ThirdPerson = false;
            Assert.IsFalse(_view.ThirdPerson, "picked: their own eyes, sled or no sled");
        }

        [UnityTest]
        public IEnumerator TheWorldMoves_AndTheSledWithIt()
        {
            yield return PickUp();
            yield return Frames(90);
            Vector3 off = _rescue.Sled.Root.position - _rider.transform.position;
            double left = _rescue.Run.MetresToGo;

            // The rider moves in the same moment, so the sled has to
            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            Physics.SyncTransforms();
            Assert.Less((_rescue.Sled.Root.position - _rider.transform.position - off).magnitude, 0.02f);

            for (int i = 0; i < 30; i++)
            {
                yield return null;
                float rope = (_rescue.Sled.Root.position - _rider.transform.position).magnitude;
                Assert.That(rope, Is.InRange(3.8f, 5.6f), "still on its rope, frame " + i);
            }
            Assert.AreEqual(RescueState.Towing, _rescue.Run.State);
            Assert.That(left - _rescue.Run.MetresToGo, Is.InRange(0.5, 20.0), "and the way goes on from where it was");
        }

        [UnityTest]
        public IEnumerator OverTheLine_TheyAreSafe_AndThereIsAnother()
        {
            yield return PickUp();
            double drop = _rescue.Run.Leg.DropZ;
            _shifter.MoveCourseTo(drop - 230.0);
            yield return Frames(60);
            Assert.IsTrue(_rescue.Hut.AnyFlag, "a line of flags across the hill");
            Assert.IsTrue(_rescue.Patroller.IsVisible, "somebody of the patrol waits there");
            Assert.AreEqual(drop, CourseOrigin.CourseZ(_rescue.Patroller.Root.position.z), 25.0, "at the line, not back at the site");
            if (_rescue.Hut.HutShown)
            {
                Assert.GreaterOrEqual(Mathf.Abs(_rescue.Hut.Position.x - _rider.transform.position.x), 12f, "the hut is out of the rider's way");
            }
            Assert.AreEqual(RescueState.Towing, _rescue.Run.State);

            Stand(_rider.transform.position.x, drop - 12.0, 14f);
            for (int i = 0; i < 180 && _rescue.Run.Delivered == 0; i++) yield return null;
            Assert.AreEqual(1, _rescue.Run.Delivered);
            Assert.AreEqual(1, _manager.CurrentRun.Rescued);
            Assert.AreEqual(1000, _manager.CurrentRun.PointsFrom(ScoreSource.Rescue));
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Tow));
            Assert.IsFalse(_view.ShowsChase, "back in the rider's own eyes");
            Assert.AreEqual("SAFE AT THE LODGE", TextOf(HudLayout.Announce));
            yield return null;
            Assert.IsFalse(_manager.CurrentRun.Towing);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "the run goes on");
            Assert.AreEqual(1, _rescue.Run.Leg.Index);

            // The next one, further down
            _shifter.MoveCourseTo(RescuePlan.Leg(1).PickupZ - 110.0);
            for (int i = 0; i < 90 && !_rescue.Run.Placed; i++) yield return null;
            Assert.IsTrue(_rescue.Run.Placed);
            Assert.IsTrue(_rescue.Sled.IsVisible);
        }

        [UnityTest]
        public IEnumerator ThroughTheIceWithTheSledOn_EndsTheRunToo()
        {
            yield return PickUp();
            yield return Frames(30);
            Assert.IsTrue(_crash.Dunk(_rider.transform.position + Vector3.forward * 20f));
            Assert.IsTrue(Heard(RescueMoment.Hurt));
            for (int i = 0; i < 260 && _manager.CurrentState == GameState.Playing; i++) yield return null;
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
            Assert.AreEqual(RunEndReason.PatientHurt, _manager.LastEndReason);
        }

        [UnityTest]
        public IEnumerator AWreckWithTheSledOn_EndsTheRun_AndSaysHowClose()
        {
            yield return PickUp();
            yield return Frames(60);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position + Vector3.back, 60f));
            Assert.IsTrue(Heard(RescueMoment.Hurt));
            float left = _manager.CurrentRun.RescueMetresLeft;
            Assert.AreEqual(_rescue.Run.Leg.DropZ - RiderZ, left, 2.0);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "a moment to see it");
            yield return Frames(40);
            Assert.IsTrue(_rescue.Sled.Tipped);
            Assert.IsFalse(_rescue.Sled.RopeShown);

            for (int i = 0; i < 200 && _manager.CurrentState == GameState.Playing; i++) yield return null;
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
            Assert.AreEqual(RunEndReason.PatientHurt, _manager.LastEndReason);
            Assert.AreEqual(left, _manager.CurrentRun.RescueMetresLeft, 1e-3, "the slide after it does not count");
            Assert.AreEqual(0f, _manager.Progress.BestDistance, "no best distance comes of it");
            Assert.Greater(_manager.Progress.BestRescueScoreOn(Difficulty.Normal), 0);

            yield return null;
            Text title = Node(MenuLayout.OverTitle).GetComponent<Text>();
            Assert.AreEqual(RescueText.Headline(left), title.text);
            Assert.LessOrEqual(title.preferredWidth, title.rectTransform.rect.width, "on one line");
            StringAssert.Contains("Skiers brought in: 0", TextOf(MenuLayout.OverNews));
        }

        [UnityTest]
        public IEnumerator AWreckBeforeThePickup_OnlyCostsTime()
        {
            yield return FindSkier();
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position + Vector3.back, 60f));
            yield return Frames(200);
            Assert.AreEqual(GameState.Playing, _manager.CurrentState);
            Assert.IsFalse(Heard(RescueMoment.Hurt));
        }

        [UnityTest]
        public IEnumerator RiddenPast_TheyWaitFurtherDown()
        {
            yield return FindSkier();
            double site = _rescue.Run.SiteZ;
            Stand((float)_rescue.Run.SiteX - 14f, site + 6.0, 14f);
            for (int i = 0; i < 180 && !Heard(RescueMoment.Missed); i++) yield return null;
            Assert.IsTrue(Heard(RescueMoment.Missed));
            Assert.IsTrue(_rescue.Run.SameSkier);
            Assert.AreEqual(0, _rescue.Run.Leg.Index);
            _shifter.MoveCourseTo(site + RescuePlan.AgainAfter - 110.0);
            for (int i = 0; i < 90 && !_rescue.Run.Placed; i++) yield return null;
            Assert.IsTrue(_rescue.Run.Placed);
            Assert.AreEqual(site + RescuePlan.AgainAfter, _rescue.Run.SiteZ, RescuePlan.SpotReach + 1.0);
        }

        [UnityTest]
        public IEnumerator AnotherMode_LeavesNothingOfItStanding()
        {
            yield return PickUp();
            _manager.EndRun(RunEndReason.Quit);
            _manager.ReturnToMenu();
            yield return null;
            Assert.IsFalse(_rescue.IsOn);
            Assert.IsFalse(_rescue.Sled.IsVisible);
            Assert.IsFalse(_rescue.Sled.RopeShown);
            Assert.IsFalse(_rescue.Site.IsVisible);
            Assert.AreEqual(1f, _physics.GetSpeedScale(SpeedSource.Tow));
            Assert.IsFalse(_view.ThirdPerson);

            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
            Assert.IsFalse(_rescue.IsOn);
        }

        [UnityTest]
        public IEnumerator TheHut_StopsARider_AndItsRoofIsRidden()
        {
            yield return PickUp();

            // High over everything, so that nothing else is met
            Vector3 floor = _rider.transform.position + new Vector3(30f, 200f, 60f);
            _rescue.Hut.PlaceHut(floor);
            Physics.SyncTransforms();
            Assert.IsTrue(_rescue.Hut.HutShown);

            Vector3 front = floor + new Vector3(0f, 1f, -8f);
            Assert.IsTrue(Physics.Raycast(front, Vector3.forward, out RaycastHit wall, 8f, OpenSnow.SolidMask, QueryTriggerInteraction.Ignore));
            Assert.AreEqual("Rock", wall.collider.tag);
            Assert.IsTrue(Physics.Raycast(floor + new Vector3(0.5f, 12f, -0.6f), Vector3.down, out RaycastHit roof, 12f, _physics.GroundMask,
                QueryTriggerInteraction.Ignore));
            Assert.IsNotNull(RoofDeck.Of(roof.collider), "over the roof");
        }

        private static Transform Node(string id)
        {
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == id) return child;
                }
            }
            Assert.Fail("nothing named " + id);
            return null;
        }

        private static string TextOf(string id) => Node(id).GetComponent<Text>().text;
    }
}
