using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Terrain;
using Shredsquatch.UI;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A race against the ghost, ridden by a rider who slides down a flat course at a set speed: the
    /// first run is recorded, the next is raced against it, and the figure rides beside the rider as far
    /// ahead or behind as it really is, goes through what is in the way, and moves with the world.
    /// </summary>
    [TestFixture]
    public class GhostRaceTests
    {
        private const float Frame = 1f / 60f;
        private const float Pace = 20f;     // m/s, the recorded run's

        /// <summary>Rides on in Update, as the physics does, and sees how far ahead the last frame showed the ghost.</summary>
        public sealed class Mover : MonoBehaviour
        {
            public GhostRace Race;
            public float Ahead;

            private void Update()
            {
                Ahead = Race.Position.z - transform.position.z;
                transform.position += new Vector3(0f, 0f, Pace * Time.deltaTime);
            }
        }

        private static readonly string[] Kept = { "PlayerProgress", GhostTapeStore.Key, GhostTapeStore.EasyKey, GhostTapeStore.HardKey, GhostTapeStore.ExtremeKey };

        private readonly string[] _saved = new string[Kept.Length];
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private GameObject _rider;
        private GhostRace _race;
        private GameObject _hudObj;
        private GameObject _wall;
        private GameObject _snow;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            for (int i = 0; i < Kept.Length; i++)
            {
                _saved[i] = PlayerPrefs.HasKey(Kept[i]) ? PlayerPrefs.GetString(Kept[i]) : null;
                PlayerPrefs.DeleteKey(Kept[i]);
            }
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            CourseOrigin.Reset();

            _manager = new GameObject("GameManager").AddComponent<GameManager>();
            _rider = new GameObject("Player");
            _manager.SetPlayerReference(_rider.transform);
            _race = new GameObject("GameModes").AddComponent<GhostRace>();
            _race.SetPlayer(_rider);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            if (_hudObj != null) Object.Destroy(_hudObj);
            if (_wall != null) Object.Destroy(_wall);     // here, so that a failure does not leave it in the next test's way
            if (_snow != null) Object.Destroy(_snow);
            Object.Destroy(_race.gameObject);
            Object.Destroy(_manager.gameObject);
            Object.Destroy(_rider);
            yield return null;
            CourseOrigin.Reset();
            for (int i = 0; i < Kept.Length; i++)
            {
                if (_saved[i] != null) PlayerPrefs.SetString(Kept[i], _saved[i]);
                else PlayerPrefs.DeleteKey(Kept[i]);
            }
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator ARun_IsRecorded_AndRaced()
        {
            yield return Record(4f);
            GhostTape tape = _manager.BestTape;
            Assert.IsNotNull(tape, "the first run is the best there is");
            Assert.AreEqual(80.0, tape.Metres, 2.0);
            Assert.AreEqual(4.0, tape.Seconds, 0.1);
            GhostTape saved = GhostTapeStore.Load();
            Assert.IsNotNull(saved);
            Assert.AreEqual(tape.Metres, saved.Metres);

            // The next run is slower: the ghost pulls ahead, by exactly as much as it should
            Restart(GameMode.Ghost);
            Assert.IsTrue(_race.IsRacing);
            yield return Slide(2f, 10f);
            Assert.IsTrue(_race.IsShown);
            Assert.AreEqual(20.0, _race.Standing.GapMetres, 1.0);
            Assert.AreEqual(1.0, _race.Standing.GapSeconds, 0.1);
            Assert.Greater(_race.FigureTriangles, 1000);
            Vector3 off = _race.Position - _rider.transform.position;
            Assert.AreEqual(20f, off.z, 1f, "drawn where it is");
            Assert.AreEqual(_race.Standing.GapMetres, off.z, 0.01);
            Assert.IsFalse(_race.IsLit, "near enough to be seen by itself");
            Assert.AreEqual(GhostCueKind.None, _race.Cue.Kind);

            // Nobody is raced on the results, and a slower run leaves the tape alone
            _manager.EndRun(RunEndReason.Caught);
            yield return null;
            yield return null;
            Assert.IsFalse(_race.IsShown);
            Assert.AreSame(tape, _manager.BestTape);
        }

        [UnityTest]
        public IEnumerator FarAhead_ItIsDrawnFarAhead_WithItsLight()
        {
            yield return Record(20f);
            Restart(GameMode.Ghost);
            yield return Slide(5f, 0f);
            Assert.AreEqual(100f, _race.Position.z - _rider.transform.position.z, 2f);
            Assert.AreEqual(_race.Standing.GapMetres, _race.Position.z - _rider.transform.position.z, 0.01);
            Assert.Less(Mathf.Abs(_race.Position.x - _rider.transform.position.x), 5f, "and no further to the side for it");
            Assert.IsTrue(_race.IsShown);
            Assert.IsTrue(_race.IsLit);
            Assert.AreEqual(GhostCueKind.None, _race.Cue.Kind);

            // Past what the figure can be seen from there is the light alone, still where the ghost is
            yield return Slide(11f, 0f);
            Assert.AreEqual(320f, _race.Position.z - _rider.transform.position.z, 3f);
            Assert.IsFalse(_race.IsShown);
            Assert.IsTrue(_race.IsLit);
            GameObject light = GameObject.Find("GhostBeacon");
            Assert.IsNotNull(light);
            Assert.AreEqual(_race.Position.z, light.transform.position.z, 0.01f);

            _manager.EndRun(RunEndReason.Caught);
            yield return null;
            yield return null;
            Assert.IsFalse(_race.IsLit);
        }

        [UnityTest]
        public IEnumerator LeftBehind_ItIsBehind_AndTheHudSaysSo()
        {
            yield return Record(12f);
            _hudObj = new GameObject("HUD");
            _hudObj.AddComponent<HUDController>();
            yield return null;
            Restart(GameMode.Ghost);
            yield return Slide(1f, Pace);
            Assert.IsNull(MarkOnTheLeft("down"));

            float last = 0f;
            for (int i = 0; i < 60; i++)
            {
                yield return Slide(Frame, 38f);
                float off = _race.Position.z - _rider.transform.position.z;
                Assert.Less(off, last + 0.01f, "it drops back without a stop or a jump");
                Assert.Less(last - off, 0.7f);
                Assert.Less(_race.Position.x - _rider.transform.position.x, -2f, "on its own side");
                last = off;
            }
            Assert.AreEqual(-18f, last, 1.5f);
            Assert.IsTrue(_race.IsShown, "for whoever looks back");
            Assert.IsFalse(_race.IsLit);
            Assert.AreEqual(GhostCueKind.Behind, _race.Cue.Kind);
            yield return null;
            Assert.IsNotNull(MarkOnTheLeft("down"), "a mark that points back");

            // Out of anyone's sight it is not drawn, and it is back where it should be when it catches up
            yield return Slide(3f, 38f);
            Assert.IsFalse(_race.IsShown);
            Assert.AreEqual(GhostCueKind.Behind, _race.Cue.Kind);
            yield return Slide(2.4f, 0f);
            Assert.IsTrue(_race.IsShown);
            Assert.AreEqual(_race.Standing.GapMetres, _race.Position.z - _rider.transform.position.z, 0.01);
        }

        // The HUD's mark on the left, when it is up and its arrow points this way
        private static GameObject MarkOnTheLeft(string way)
        {
            GameObject arrow = GameObject.Find(UI.Layout.HudLayout.GhostCueLeftArrow);
            if (arrow == null) return null;
            bool down = Vector3.Dot(arrow.transform.right, Vector3.down) > 0.99f;
            return down == (way == "down") ? arrow : null;
        }

        [UnityTest]
        public IEnumerator EachDifficulty_HasItsOwnRunToRace()
        {
            yield return Record(4f);
            GhostTape normal = _manager.BestTapeFor(Difficulty.Normal);
            Assert.IsNotNull(normal);
            Assert.IsNull(_manager.BestTapeFor(Difficulty.Hard));

            // Shorter than Normal's best, and the best there is on Hard
            Restart(GameMode.Ghost, Difficulty.Hard);
            Assert.IsFalse(_race.IsRacing, "nobody has ridden on Hard yet");
            yield return Slide(3.5f, 15f);
            _manager.EndRun(RunEndReason.Caught);
            GhostTape hard = _manager.BestTapeFor(Difficulty.Hard);
            Assert.IsNotNull(hard);
            Assert.AreSame(hard, _manager.BestTape, "that of the run's difficulty");
            Assert.AreSame(normal, _manager.BestTapeFor(Difficulty.Normal));
            Assert.AreEqual(hard.Metres, GhostTapeStore.Load(Difficulty.Hard).Metres);
            Assert.AreEqual(normal.Metres, GhostTapeStore.Load().Metres);
            Assert.IsNull(GhostTapeStore.Load(Difficulty.Easy));
        }

        [UnityTest]
        public IEnumerator WithNoRunToRace_TheRunIsRidden_AndRecorded()
        {
            _manager.StartRun(GameMode.Ghost);
            Assert.IsFalse(_race.IsRacing);
            yield return Slide(3.5f, Pace);
            Assert.IsFalse(_race.IsShown);
            _manager.EndRun(RunEndReason.Caught);
            Assert.IsNotNull(_manager.BestTape);
        }

        [UnityTest]
        public IEnumerator OtherModes_ShowNoGhost_AndLeaveNoTape()
        {
            yield return Record(3.5f);
            GhostTape tape = _manager.BestTape;
            Restart(GameMode.Storm);
            yield return Slide(5f, 25f);
            Assert.IsFalse(_race.IsRacing);
            Assert.IsFalse(_race.IsShown);
            _manager.EndRun(RunEndReason.Caught);
            Assert.AreSame(tape, _manager.BestTape, "a storm is not the mountain");
        }

        [UnityTest]
        public IEnumerator UnevenFrames_DoNotShakeIt()
        {
            yield return Record(8f);
            Restart(GameMode.Ghost);
            yield return Slide(1f, Pace - 5f);      // near enough ahead to be drawn exactly where it is

            Mover mover = _rider.AddComponent<Mover>();
            mover.Race = _race;
            for (int i = 0; i < 30; i++) yield return null;
            float first = mover.Ahead;
            Assert.AreEqual(5f, first, 1f);
            for (int i = 0; i < 80; i++)
            {
                Time.captureDeltaTime = i % 2 == 0 ? 2f * Frame : Frame;
                yield return null;
                Assert.AreEqual(first, mover.Ahead, 0.12f, "frame " + i);
            }
        }

        [UnityTest]
        public IEnumerator TheWin_WaitsForTheLineThatIsUp_AndIsSaidOnce()
        {
            yield return Record(3.5f);
            _hudObj = new GameObject("HUD");
            HUDController hud = _hudObj.AddComponent<HUDController>();
            yield return null;
            Restart(GameMode.Ghost);
            yield return Slide(2f, 25f);
            Assert.IsFalse(_race.Standing.IsBeaten);
            Assert.IsFalse(hud.IsAnnouncing);

            // A section's banner is up as the rider passes the place where the best run ended
            Assert.IsTrue(hud.AnnounceAs(AnnounceSource.Course, "A LINE", null, 1.5f, Color.white));
            yield return Slide(1f, 25f);
            Assert.IsTrue(_race.Standing.IsBeaten);
            Assert.IsTrue(hud.IsAnnouncing);

            yield return Slide(1f, 25f);
            Assert.IsTrue(hud.IsAnnouncing, "that line is over: this one is the win");
            yield return Slide(GhostText.BannerSeconds, 25f);
            Assert.IsFalse(hud.IsAnnouncing, "said once");
        }

        [UnityTest]
        public IEnumerator BesideTheRider_NeverOnTop_ThroughAWall()
        {
            yield return Record(6f);
            Restart(GameMode.Ghost);

            // Across its whole way, where it will be in a second
            _wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _wall.transform.position = new Vector3(0f, 0f, 30f);
            _wall.transform.localScale = new Vector3(60f, 20f, 1f);

            float last = float.MinValue;
            for (int i = 0; i < 240; i++)
            {
                yield return Slide(Frame, Pace);
                Vector3 off = _race.Position - _rider.transform.position;
                Assert.IsTrue(_race.IsShown);
                // A thousandth over, for the rounding of a place in the world
                Assert.IsTrue(GhostPlace.IsClear(off.x * 1.001, off.z * 1.001), "on top of the rider at " + off);
                Assert.Less(Mathf.Abs(off.x), 5f);
                Assert.Greater(_race.Position.z, last, "held up");
                last = _race.Position.z;
            }
            Assert.Greater(last, 60f, "through the wall");
            Assert.AreEqual(0.0, _race.Standing.GapMetres, 1.0);
        }

        [UnityTest]
        public IEnumerator WhereItsSideIsBlocked_ItGoesToTheOther()
        {
            yield return Record(8f);
            Restart(GameMode.Ghost);
            yield return Slide(1f, Pace);
            Assert.Less(_race.Position.x - _rider.transform.position.x, -2f, "on the left");
            _race.Blocked = (x, courseZ, radius) => x < _rider.transform.position.x;
            yield return Slide(3f, Pace);
            Assert.Greater(_race.Position.x - _rider.transform.position.x, 2f, "on the right");
        }

        [UnityTest]
        public IEnumerator TheWorldMoves_AndTheGhostWithIt()
        {
            yield return Record(6f);
            Restart(GameMode.Ghost);
            yield return Slide(1f, Pace);
            Vector3 off = _race.Position - _rider.transform.position;

            void Follow(Vector3 delta) => _rider.transform.position += delta;
            CourseOrigin.Shifted += Follow;
            try
            {
                CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
                Assert.Less((_race.Position - _rider.transform.position - off).magnitude, 0.01f, "in the same moment");
                yield return Slide(Frame, Pace);
                Assert.Less((_race.Position - _rider.transform.position - off).magnitude, 0.2f, "and a frame on");
                Assert.AreEqual(0.0, _race.Standing.GapMetres, 1.0);
            }
            finally
            {
                CourseOrigin.Shifted -= Follow;
            }
        }

        [UnityTest]
        public IEnumerator TheWorldMoves_AndTheLightWithIt()
        {
            yield return Record(8f);
            Restart(GameMode.Ghost);
            yield return Slide(5f, 0f);
            Assert.IsTrue(_race.IsLit);
            Transform light = GameObject.Find("GhostBeacon").transform;
            Vector3 off = light.position - _rider.transform.position;

            void Follow(Vector3 delta) => _rider.transform.position += delta;
            CourseOrigin.Shifted += Follow;
            try
            {
                CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
                Assert.Less((light.position - _rider.transform.position - off).magnitude, 0.01f, "in the same moment");
                yield return Slide(Frame, 0f);
                Assert.Less((light.position - _rider.transform.position - off).magnitude, 1f, "and a frame on");
            }
            finally
            {
                CourseOrigin.Shifted -= Follow;
            }
        }

        [UnityTest]
        public IEnumerator PastTheEndOfItsRun_ItFadesAway()
        {
            yield return Record(3.5f);
            Restart(GameMode.Ghost);
            yield return Slide(4f, 30f);
            Assert.IsTrue(_race.Standing.IsOver);
            Assert.Greater(_race.Standing.BeatenBy, 20.0);
            yield return Slide(2f, 30f);
            Assert.IsFalse(_race.IsShown);
        }

        [UnityTest]
        public IEnumerator Paused_ItWaits()
        {
            yield return Record(6f);
            Restart(GameMode.Ghost);
            yield return Slide(1f, Pace);
            _manager.PauseGame();
            Vector3 at = _race.Position;
            for (int i = 0; i < 10; i++) yield return null;
            Assert.IsTrue(_race.IsShown);
            Assert.AreEqual(at, _race.Position);
        }

        [UnityTest]
        public IEnumerator OverEveryKindOfCrevasse_ItGoesAsIfTheIceWereWhole([Values] CrevasseKind kind)
        {
            const int seed = 42;
            yield return Record(4f);

            // The rider stands above a hole, over the widest it gets in its first 40 m (a snake is somewhere else by its middle),
            // so that the ghost, 3 m or so beside them, meets it
            var settings = new TerrainFeatureSettings();
            var found = new List<Crevasse>();
            GlacierLayout.CrevassesInRect(seed, settings, -700, GlacierLayout.FieldStart(0), 700, GlacierLayout.FieldEnd(seed, 0), found);
            Crevasse hole = found.Find(c => c.Kind == kind && c.Piece == 0);
            Assert.Greater(hole.Width, 0, "seed " + seed + " has a " + kind);
            int first = 0, end = 0;
            for (int row = hole.Top; row < hole.Bottom && (row - hole.Top) * GlacierLayout.Quad <= 40; row++)
            {
                if (hole.TryGetSpan(row, out int left, out int right) && right - left > end - first) { first = left; end = right; }
            }
            float x = (first + end) * 2f, z = (float)hole.MinZ - 8f;

            _snow = new GameObject("TerrainGenerator");
            var terrain = _snow.AddComponent<TerrainGenerator>();
            terrain.SetSeed(seed);
            _rider.transform.position = new Vector3(x, 0f, z);
            terrain.SetPlayerReference(_rider.transform);
            terrain.GenerateInitialChunks();
            Assert.IsTrue(terrain.TryGetSurfaceHeight(x, z, out float snow));
            _race.SetTerrain(terrain);

            _rider.transform.position = new Vector3(x, snow, z);
            _manager.StartRun(GameMode.Ghost);
            int over = 0;
            for (int i = 0; i < 210; i++)
            {
                yield return null;
                if (!_race.IsShown) continue;
                Vector3 at = _race.Position;
                if (!GlacierLayout.IsCrevasse(seed, settings, at.x, at.z)) continue;
                over++;
                Assert.Greater(at.y, terrain.ModelledGroundHeight(at.x, at.z) - 1.6f, "gone down the " + kind + " " + (at.z - hole.MinZ) + " m on");
            }
            Assert.Greater(over, 5, "it went over one");
        }

        private IEnumerator Record(float seconds)
        {
            _rider.transform.position = Vector3.zero;
            _manager.StartRun(GameMode.Standard);
            yield return Slide(seconds, Pace);
            _manager.EndRun(RunEndReason.Caught);
            yield return null;
        }

        // The rider goes back to the top as the run starts, as in the game
        private void Restart(GameMode mode, Difficulty difficulty = Difficulty.Normal)
        {
            _rider.transform.position = Vector3.zero;
            _manager.StartRun(mode, difficulty);
        }

        private IEnumerator Slide(float seconds, float speed)
        {
            int frames = Mathf.Max(1, Mathf.RoundToInt(seconds / Frame));
            for (int i = 0; i < frames; i++)
            {
                _rider.transform.position += new Vector3(0f, 0f, speed * Frame);
                yield return null;
            }
        }
    }
}
