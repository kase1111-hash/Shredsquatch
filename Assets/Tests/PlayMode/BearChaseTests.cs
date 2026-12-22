using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Wildlife;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The bear chase in a code-built world: a game in a Standard run, a bare rider object the
    /// test moves by hand, and the wildlife director with natural spawning off, so the only bear
    /// is the scripted one. No terrain (the bear runs on level) unless a test makes the mountain,
    /// no camera (nothing is in sight).
    /// </summary>
    [TestFixture]
    public class BearChaseTests
    {
        private const float StartGap = 100f;    // beyond BearChase.StartleGap: the bear waits

        private GameObject _gameObj;
        private GameObject _rider;
        private GameObject _wildlifeObj;
        private GameObject _terrainObj;
        private GameManager _game;
        private WildlifeDirector _wildlife;
        private float _savedTimeScale;
        private float _savedCaptureDeltaTime;

        private int _bearPayouts;
        private int _bearPoints;
        private int _appeared;
        private int _stumbled;
        private int _tagged;
        private int _taggedPoints;
        private int _gotAway;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _savedTimeScale = Time.timeScale;
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.timeScale = 1f;

            _gameObj = new GameObject("GameManager");
            _game = _gameObj.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Rider");
            _rider.transform.position = Vector3.zero;
            _game.SetPlayerReference(_rider.transform);

            _wildlifeObj = new GameObject("Wildlife");
            _wildlife = _wildlifeObj.AddComponent<WildlifeDirector>();
            _wildlife.SetPlayer(_rider);
            _wildlife.Spawning = false;

            _bearPayouts = 0;
            _bearPoints = 0;
            _appeared = 0;
            _stumbled = 0;
            _tagged = 0;
            _taggedPoints = 0;
            _gotAway = 0;
            _game.OnTargetScored += CountPayout;
            WildlifeEvents.Happened += CountNews;
            yield return null;      // the director finds the game in Start

            _game.StartRun(GameMode.Standard);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            WildlifeEvents.Happened -= CountNews;
            if (_game != null) _game.OnTargetScored -= CountPayout;

            if (_wildlifeObj != null) Object.Destroy(_wildlifeObj);
            if (_terrainObj != null) Object.Destroy(_terrainObj);
            if (_rider != null) Object.Destroy(_rider);
            if (_gameObj != null) Object.Destroy(_gameObj);

            Time.timeScale = _savedTimeScale;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            yield return null;
        }

        private void CountPayout(TargetScore score)
        {
            if (score.Kind != ScoreTargetKind.Bear) return;
            _bearPayouts++;
            _bearPoints += score.Points;
        }

        private void CountNews(WildlifeNews news)
        {
            switch (news.Moment)
            {
                case WildlifeMoment.BearAppeared:
                    _appeared++;
                    break;
                case WildlifeMoment.BearStumbled:
                    _stumbled++;
                    break;
                case WildlifeMoment.BearTagged:
                    _tagged++;
                    _taggedPoints += news.Points;
                    break;
                case WildlifeMoment.BearGotAway:
                    _gotAway++;
                    break;
            }
        }

        [UnityTest]
        public IEnumerator StartledBear_RunsDownTheSlope()
        {
            BearActor bear = _wildlife.Bears.SpawnBear(new Vector3(0f, 0f, StartGap), 0f);
            yield return null;
            yield return null;

            Assert.AreEqual(BearState.Waiting, bear.State, "out of range, it waits");
            Assert.IsFalse(_wildlife.Bear.Active, "no chase on the HUD yet");
            Vector3 start = bear.transform.position;

            bear.Startle();
            Assert.AreEqual(BearState.Startled, bear.State, "up on its hind legs");
            Assert.AreEqual(1, _appeared, "it says it appeared");

            yield return RunFor(1.5f, null, 0f);

            Assert.AreEqual(BearState.Running, bear.State, "then it runs");
            Assert.Greater(bear.transform.position.z, start.z + 5f, "down the slope (+Z)");
            Assert.Greater(bear.Speed, 5f, "picking up speed");
            Assert.Greater(bear.Body.Velocity.z, 5f, "its body says how it moves, so throws lead it");
            Assert.IsTrue(_wildlife.Bear.Active, "the HUD shows the chase");
            Assert.AreEqual(bear.Distance, _wildlife.Bear.Gap, 0.01f, "the HUD's gap is the bear's distance");
            Assert.AreEqual(BearChase.TagRadius, _wildlife.Bear.TagRadius);
            Assert.AreEqual(0, _gotAway, "it has not got away");
        }

        [UnityTest]
        public IEnumerator ThrowAtTheRunningBear_TripsIt_AndIsAHit()
        {
            BearActor bear = _wildlife.Bears.SpawnBear(new Vector3(0f, 0f, StartGap), 0f);
            yield return null;
            bear.Startle();

            // Ride along behind it until it has been running long enough to trip
            yield return RunFor(BearChase.StartleSeconds + BearChase.FirstStumbleAfter + 0.7f, bear, 60f);
            Assert.AreEqual(BearState.Running, bear.State, "running hard");

            float before = bear.Speed;
            Assert.Greater(before, 10f, "at speed");

            ShotInfo shot = SnowballAt(bear);
            Assert.IsTrue(bear.OnShot(shot), "a hit shows the hit marker");
            Assert.AreEqual(BearState.Stumbling, bear.State, "it trips");
            Assert.LessOrEqual(bear.Speed, before * BearChase.StumbleSpeedKept + 0.01f, "it loses half its speed at once");
            Assert.AreEqual(1, _stumbled, "it says it stumbled");
            Assert.IsTrue(_wildlife.Bear.Stumbling, "the HUD shows the stumble");
            Assert.AreEqual(0, _bearPayouts, "a stumble pays nothing");

            float tripped = bear.Speed;
            yield return RunFor(0.2f, bear, 60f);
            Assert.Less(bear.Speed, tripped, "and slows on while it is down");

            Assert.IsTrue(bear.OnShot(SnowballAt(bear)), "another hit straight away still shows the marker");
            Assert.AreEqual(1, _stumbled, "but trips it no further");
        }

        [UnityTest]
        public IEnumerator RidingIntoTheBear_TagsItOnce_ForTheBearPoints()
        {
            BearActor bear = _wildlife.Bears.SpawnBear(new Vector3(0f, 0f, StartGap), 0f);
            yield return null;
            bear.Startle();
            yield return RunFor(BearChase.StartleSeconds + 0.3f, bear, 40f);
            Assert.AreEqual(BearState.Running, bear.State, "the chase is on");
            Assert.AreEqual(0, _game.CurrentRun.TargetPoints, "nothing paid yet");
            Assert.AreEqual(WildlifeArt.BareBear, bear.Body.Variant, "nothing on its neck");

            // Close right in on its tail and stay there a while
            yield return RunFor(1.5f, bear, 1f);

            Assert.AreEqual(BearEnd.Tagged, bear.End, "the chase ends as a tag");
            Assert.AreEqual(WildlifeArt.CollaredBear, bear.Body.Variant, "it wears the tracking collar now");
            Assert.AreEqual(1, _game.CurrentRun.TimesFrom(ScoreSource.Bear), "one bear tagged on the receipt");
            Assert.IsFalse(bear.IsChasing, "and is over");
            Assert.IsFalse(bear.Body.GoesLikeABoard, "tagged, it tumbles on at its pace across the ground, and a throw leads it so");
            Assert.IsFalse(_wildlife.Bear.Active, "the HUD lets it go");
            Assert.AreEqual(1, _bearPayouts, "paid exactly once");
            Assert.AreEqual(Constants.Targets.BearTag, _bearPoints, "the bear's points");
            Assert.AreEqual(Constants.Targets.BearTag, _game.CurrentRun.TargetPoints, "counted in the run");
            Assert.AreEqual(1, _tagged, "it says it was tagged");
            Assert.AreEqual(Constants.Targets.BearTag, _taggedPoints, "with what it paid");
            Assert.AreEqual(0, _gotAway, "it did not get away");
        }

        [UnityTest]
        public IEnumerator CloseBehindIt_ItStopsWeaving()
        {
            BearActor bear = _wildlife.Bears.SpawnBear(new Vector3(0f, 0f, StartGap), 0f);
            yield return null;
            bear.Startle();

            // Well back, it weaves from side to side down the slope...
            float wide = 0f;
            yield return RunFor(BearChase.StartleSeconds + 1.5f * BearPath.WeavePeriod, bear, 60f,
                () => wide = Mathf.Max(wide, Mathf.Abs(bear.Body.Velocity.x)));
            Assert.AreEqual(BearState.Running, bear.State, "running");
            Assert.Greater(wide, 3f, "60 m back, it weaves");

            // ...and with the rider in sprint range it runs straight (nothing else here turns it:
            // no groomed runs, no trees), so a throw that leads it goes where it will be
            yield return RunFor(0.5f, bear, 20f);
            float straight = 0f;
            yield return RunFor(1.5f * BearPath.WeavePeriod, bear, 20f,
                () => straight = Mathf.Max(straight, Mathf.Abs(bear.Body.Velocity.x)));
            Assert.AreEqual(BearState.Running, bear.State, "still running");
            Assert.Less(straight, 0.05f, "20 m back, it runs straight down the slope");
        }

        [UnityTest]
        public IEnumerator OnTheMountain_TheSlopeSlowsItAsItSlowsABoard()
        {
            // The real mountain under the chase (its features off: no rollers, drops or runs), and
            // frames of a fixed length, so each step is long enough to measure
            _terrainObj = new GameObject("TerrainGenerator");
            var terrain = _terrainObj.AddComponent<TerrainGenerator>();
            terrain.Features.Enabled = false;
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            _wildlife.SetTerrain(terrain);
            Time.captureDeltaTime = 1f / 60f;

            BearActor bear = _wildlife.Bears.SpawnBear(new Vector3(0f, 0f, StartGap), 0f);
            yield return null;
            bear.Startle();
            yield return RunFor(BearChase.StartleSeconds + 0.2f, bear, 60f);
            Assert.AreEqual(BearState.Running, bear.State, "the chase is on");

            // Each frame: how much of its speed it made across the ground, against the share a
            // board's would on that snow going that way (Vector3.ProjectOnPlane(forward, normal)
            // keeps of its forward, worked back from the way it went, times the raise the
            // steepness along that way gives a board's top speed). The step it took was laid
            // onto the slope it left; the way its body says it goes on (for a throw to lead it by)
            // is laid onto the slope under it now
            int frames = 0;
            float shares = 0f, off = 0f, offGoing = 0f;
            Vector3 from = bear.transform.position;
            yield return RunFor(3f, bear, 60f, () =>
            {
                Vector3 to = bear.transform.position;
                var across = new Vector2(to.x - from.x, to.z - from.z) / Time.deltaTime;
                Vector3 going = bear.Body.Velocity;
                var goingAcross = new Vector2(going.x, going.z);
                if (bear.State == BearState.Running && bear.Speed > 5f && across.magnitude > 1f && goingAcross.magnitude > 1f
                    && TryNormal(terrain, from.x, from.z, out Vector3 left) && TryNormal(terrain, to.x, to.z, out Vector3 under))
                {
                    float share = BoardShare(across, left);
                    shares += share;
                    off += Mathf.Abs(across.magnitude / bear.Speed - share);
                    offGoing += Mathf.Abs(goingAcross.magnitude / bear.Speed - BoardShare(goingAcross, under));
                    frames++;
                }
                from = to;
            });

            Assert.Greater(frames, 60, "it ran on the snow");
            Assert.Less(shares / frames, 0.995f, "the snow it ran on slopes");
            Assert.Less(off / frames, 0.002f, "and the slope takes its share of the bear's speed, as it does of a board's");
            Assert.Less(offGoing / frames, 0.002f, "and its body says it goes on so from where it is, so a throw leads it so");
            Assert.IsTrue(bear.Body.GoesLikeABoard, "running, it goes like a board");
        }

        // The share of a board's speed that the slope with this normal leaves it across the ground,
        // going this way across it, raised as the steepness along that way raises a board's top
        // speed (BoardSpeed.TopScale; BearPath.OnSnow worked back)
        private static float BoardShare(Vector2 across, Vector3 normal)
        {
            Vector2 way = across.normalized;
            var tilt = new Vector2(normal.x, normal.z);
            Vector2 heading = way + tilt * (Vector2.Dot(way, tilt) / (normal.y * normal.y));
            Vector2 h = heading.normalized;
            float raised = BoardSpeed.TopScale(BoardSpeed.GradeAlong(h.x, h.y, normal.x, normal.y, normal.z));
            return raised / heading.magnitude;
        }

        // Let the game run for seconds (as the director counts them). With a bear, the rider rides
        // along gap metres up the slope behind it (on its tail when gap is small). look, if given,
        // is called after every frame.
        private IEnumerator RunFor(float seconds, BearActor bear, float gap, System.Action look = null)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (bear != null && bear.State != BearState.Gone)
                {
                    Vector3 at = bear.transform.position;
                    _rider.transform.position = new Vector3(at.x, at.y, at.z - gap);
                }
                yield return null;
                elapsed += Mathf.Min(Time.deltaTime, 0.1f);
                look?.Invoke();
            }
        }

        // The snow's normal as the director finds it for the bear (TryGetGround: 1.5 m either way)
        private static bool TryNormal(TerrainGenerator terrain, float x, float z, out Vector3 normal)
        {
            const float step = 1.5f;
            normal = Vector3.up;
            if (!terrain.TryGetGroundHeight(x + step, z, out float east)
                || !terrain.TryGetGroundHeight(x - step, z, out float west)
                || !terrain.TryGetGroundHeight(x, z + step, out float south)
                || !terrain.TryGetGroundHeight(x, z - step, out float north))
            {
                return false;
            }

            normal = new Vector3(west - east, 2f * step, north - south).normalized;
            return true;
        }

        private ShotInfo SnowballAt(BearActor bear)
        {
            Vector3 point = bear.transform.position + Vector3.up;
            Vector3 from = _rider.transform.position + Vector3.up * 1.5f;
            Vector3 direction = (point - from).normalized;
            return new ShotInfo(AmmoKind.Snowball, point, -direction, direction, 25f, Color.white,
                _rider.transform.position);
        }
    }
}
