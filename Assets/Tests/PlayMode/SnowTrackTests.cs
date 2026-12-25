using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tracks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The marks in the snow on a mountain built in code (2 m between grid points, chunks on
    /// layer 0) with a rider on it: the board's groove lies on the snow as its collider has it,
    /// the line breaks in the air and on a teleport and keeps what it laid, a crash leaves a
    /// sitzmark where its slide stops, and a new run or the title leaves the snow clean. The mountain is bare (no
    /// kickers, boxes or cliffs), so the rider's way down is the same whatever the day's seed.
    /// </summary>
    [TestFixture]
    public class SnowTrackTests
    {
        private const float StartZ = 40f;
        private const float RideSpeed = 12f;    // m/s, under the board's cruising speed
        private const float JumpSpeed = 6f;     // m/s up
        private const float Across = 12f;       // a teleport across the slope, shorter than TrackPen.MaxJump
        private const float MostAbove = 0.03f;  // the marks lie no more than 3 cm above the snow

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly RaycastHit[] _hits = new RaycastHit[16];

        private GameObject _managerObject;
        private GameObject _terrainObject;
        private GameObject _rider;
        private GameObject _tracksObject;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private PlayerController _player;
        private SnowboardPhysics _physics;
        private SnowTrackSystem _tracks;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
            yield return null;

            _rider = new GameObject("Player");
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrainObject = new GameObject("TerrainGenerator");
            _terrain = _terrainObject.AddComponent<TerrainGenerator>();
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();

            // The start line on the snow: PlayerController takes it as the spawn point when it wakes
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start should be on loaded snow");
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
            _manager.SetPlayerReference(_rider.transform);

            _tracksObject = new GameObject("SnowTracks");
            _tracks = _tracksObject.AddComponent<SnowTrackSystem>();
            _tracks.SetTerrain(_terrain);
            _tracks.SetPlayer(_rider);

            // Everyone's Start: from here on the marks and the rider hear the run start
            yield return null;
            Assert.IsNotNull(_rider.GetComponent<BoardTracks>(), "SetPlayer gives the rider's board its tracks");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_rider != null) Object.Destroy(_rider);
            if (_tracksObject != null) Object.Destroy(_tracksObject);
            if (_terrainObject != null) Object.Destroy(_terrainObject);
            if (_managerObject != null) Object.Destroy(_managerObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Riding_LaysAGroove_OnTheSnow()
        {
            yield return SetOff();
            yield return new WaitForSeconds(2f);
            yield return HoldStill();

            int grooves = _tracks.CountOf(TrackKind.Groove);
            Assert.Greater(grooves, 5, "riding the snow should leave a groove behind the board");
            Assert.AreEqual(grooves, _tracks.SegmentCount, "a board riding straight leaves nothing but its groove");

            Mesh mesh = TrackMesh();
            Assert.AreEqual(SnowTrackSystem.Capacity * TrackRing.VerticesPerSegment, mesh.vertexCount,
                "the mesh holds every slot from the start");

            int drawn = ReadDrawn();
            Assert.AreEqual(grooves, drawn, "every segment laid is drawn");
            AssertOnTheSnow(drawn);
            AssertNoLongSegments(drawn);

            // All of it in one draw, after the sky and before the falling snow
            MeshRenderer[] renderers = _tracksObject.GetComponentsInChildren<MeshRenderer>();
            Assert.AreEqual(1, renderers.Length, "one renderer draws every mark");
            Assert.IsTrue(renderers[0].enabled, "the marks should be drawn");
            Assert.AreEqual(SnowTrackSystem.RenderQueue, renderers[0].sharedMaterial.renderQueue);
        }

        [UnityTest]
        public IEnumerator TheLine_BreaksInTheAir_AndStartsAgainOnLanding()
        {
            yield return SetOff();
            yield return new WaitForSeconds(1.2f);
            yield return UntilGrounded(2f);

            int before = _tracks.CountOf(TrackKind.Groove);
            Assert.Greater(before, 0, "the board should be cutting a line before the jump");

            float takeoff = _rider.transform.position.z;
            _physics.ApplyJumpForce(JumpSpeed);
            yield return null;
            yield return UntilGrounded(6f);
            Assert.IsTrue(_physics.IsGrounded, "the rider should come back down onto the snow");

            float landing = _rider.transform.position.z;
            Assert.Greater(landing - takeoff, 3f, "the jump should carry the rider down the slope");

            yield return new WaitForSeconds(1.2f);
            yield return HoldStill();

            Assert.Greater(_tracks.CountOf(TrackKind.Groove), before, "the line should start again on landing");

            // The line is laid from under the board's nose, 0.7 m ahead of the feet: from just
            // past the takeoff to the landing there is nothing
            int drawn = ReadDrawn();
            AssertNoLongSegments(drawn);
            for (int s = 0; s < drawn; s++)
            {
                for (int end = 0; end < 2; end++)
                {
                    float z = Middle(s, end == 1).z;
                    Assert.IsFalse(z > takeoff + 1f && z < landing + 0.5f,
                        $"segment {s} has a cross-section at z {z}, in the air between {takeoff} and {landing}");
                }
            }
        }

        [UnityTest]
        public IEnumerator ATeleport_BreaksTheLine_AndKeepsWhatItLaid()
        {
            yield return SetOff();
            yield return new WaitForSeconds(1.5f);

            int before = _tracks.SegmentCount;
            Assert.Greater(before, 0, "the board should be cutting a line");

            // Straight across the slope, nearer than the pen would break a line by itself
            Assert.Less(Across, TrackPen.MaxJump);
            Vector3 from = _rider.transform.position;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(from.x + Across, from.z, out float ground));
            _player.TeleportTo(new Vector3(from.x + Across, ground + 0.05f, from.z), _rider.transform.rotation);
            Assert.GreaterOrEqual(_tracks.SegmentCount, before, "a teleport keeps the marks already laid");

            // The teleport stopped the board
            _physics.ApplyBoost(RideSpeed);
            yield return new WaitForSeconds(1.5f);
            yield return HoldStill();

            int drawn = ReadDrawn();
            AssertNoLongSegments(drawn);

            int oldLine = 0;
            int newLine = 0;
            for (int s = 0; s < drawn; s++)
            {
                for (int end = 0; end < 2; end++)
                {
                    Vector3 middle = Middle(s, end == 1);
                    float side = middle.x - from.x;
                    if (side < Across / 3f)
                    {
                        oldLine++;
                    }
                    else if (side > Across * 2f / 3f)
                    {
                        newLine++;
                    }
                    else
                    {
                        Assert.Fail($"segment {s} has a cross-section at {middle}, between the line before the teleport and the one after it");
                    }
                }
            }

            Assert.Greater(oldLine, 0, "the line from before the teleport should still be there");
            Assert.Greater(newLine, 0, "a new line should start where the rider was put down");
        }

        [UnityTest]
        public IEnumerator ACrash_LeavesASitzmark_WhereTheSlideStops()
        {
            yield return SetOff();
            yield return new WaitForSeconds(1f);
            yield return UntilGrounded(2f);
            Assert.IsTrue(_physics.IsGrounded, "the rider should be on the snow");
            Assert.AreEqual(0, _tracks.CountOf(TrackKind.Slide), "riding leaves no body marks");

            // Knocked down from behind: the body tumbles on down the slope, and the sitzmark is pressed
            // where the slide stops (CrashHandler.OnSlideStopped), not where the rider went down
            var crash = _rider.GetComponent<CrashHandler>();
            Vector3 down = _rider.transform.position;
            Vector3 stoppedAt = Vector3.zero;
            int stops = 0;
            crash.OnSlideStopped += (position, direction) =>
            {
                stops++;
                stoppedAt = position;
            };
            Assert.IsTrue(crash.Knockdown(down - _rider.transform.forward, 60f), "the knockdown should take");
            Assert.AreEqual(0, _tracks.CountOf(TrackKind.Slide), "no sitzmark until the slide stops");

            // While the body slides it smears the snow (body-slide segments, also TrackKind.Slide), so
            // the count is read every frame until the slide stops; the stamp then adds its two
            // segments, plus at most the smear's one pending section that the stamp's lift lays
            float until = Time.time + 2f;
            int beforeStop = 0;
            while (crash.IsInRagdoll && Time.time < until)
            {
                if (stops == 0) beforeStop = _tracks.CountOf(TrackKind.Slide);
                yield return null;
            }
            Assert.AreEqual(1, stops, "the slide should stop once");
            Assert.Greater(beforeStop, 0, "the sliding body should smear the snow");
            int added = _tracks.CountOf(TrackKind.Slide) - beforeStop;
            Assert.That(added, Is.InRange(2, 3), "a crash on the snow should leave one sitzmark (two segments) where the slide stops");

            yield return HoldStill();

            // The sitzmark is the last thing laid; its middle cross-section is where the slide stopped
            int drawn = ReadDrawn();
            AssertOnTheSnow(drawn);
            Vector3 middle = Middle(drawn - 1, false);
            Assert.Less(new Vector2(middle.x - stoppedAt.x, middle.z - stoppedAt.z).magnitude, 0.05f,
                $"the sitzmark at {middle} should lie where the slide stopped, {stoppedAt}");
            Assert.Greater(new Vector2(middle.x - down.x, middle.z - down.z).magnitude, 1f,
                $"the sitzmark at {middle} should not lie where the rider went down, {down}");
        }

        [UnityTest]
        public IEnumerator ASled_LeavesTwoGrooves_AndNothingBetweenThem()
        {
            // Off to one side of the rider, straight down the hill
            const float x = 8f;
            int stroke = _tracks.OpenStroke(TrackProfile.NpcMinSpacing, TrackProfile.NpcMaxSpacing);
            Assert.GreaterOrEqual(stroke, 0);
            var look = new TrackLook(TrackKind.Runners, 0.6f, 0.8f, 0f, 20f);
            for (float z = StartZ; z < StartZ + 12f; z += 0.25f) _tracks.Mark(stroke, new Vector3(x, 0f, z), 0f, look, true);
            _tracks.CloseStroke(stroke);
            yield return null;

            int laid = _tracks.CountOf(TrackKind.Runners);
            Assert.Greater(laid, 8);
            Assert.AreEqual(0, laid % 2, "one groove under each runner");

            // Only what is drawn: past it the buffer holds whatever was in that memory before
            int drawn = ReadDrawn() * TrackRing.VerticesPerSegment;
            int left = 0, right = 0;
            for (int i = 0; i < drawn; i++)
            {
                Vector3 v = _vertices[i];
                float off = v.x - x;
                if (Mathf.Abs(off) > 0.4f || v.z < StartZ || v.z > StartZ + 12f) continue;
                Assert.Greater(Mathf.Abs(off), 0.15f, "the snow between them is left alone");
                if (off < 0f) left++; else right++;
            }
            Assert.Greater(left, 0);
            Assert.AreEqual(left, right);
        }

        [UnityTest]
        public IEnumerator ARunStart_AndTheTitle_ClearEveryMark()
        {
            // At the title the board lays nothing: only what is marked here is on the snow
            float z = StartZ + 10f;
            int stroke = _tracks.OpenStroke();
            Assert.GreaterOrEqual(stroke, 0, "a stroke should be free");

            Line(stroke, z, z + 8f);
            Print(new Vector3(-4f, 0f, z + 3f));
            Print(new Vector3(0f, 0f, -50000f));
            Assert.AreEqual(2, _tracks.CountOf(TrackKind.Print), "a print is two segments, and none where no snow is loaded");
            Assert.GreaterOrEqual(_tracks.CountOf(TrackKind.Slide), 4, "the line should be laid at least every 1.4 m");
            yield return null;
            AssertOnTheSnow(ReadDrawn());

            // A run starts on clean snow
            _manager.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _tracks.SegmentCount, "a new run should start on clean snow");

            // Held still from here on, so the board lays nothing
            _manager.PauseGame();
            yield return null;
            Assert.AreEqual(0, ReadDrawn(), "nothing should be drawn");

            // The open stroke starts afresh: its next line does not reach back to before the clear
            Line(stroke, z + 12f, z + 20f);
            Print(new Vector3(-4f, 0f, z + 15f));
            Assert.Greater(_tracks.SegmentCount, 0);
            yield return null;

            int drawn = ReadDrawn();
            for (int s = 0; s < drawn; s++)
            {
                for (int end = 0; end < 2; end++)
                {
                    Vector3 middle = Middle(s, end == 1);
                    if (middle.x < 0f) continue;   // the print
                    Assert.GreaterOrEqual(middle.z, z + 12f - 0.01f,
                        $"segment {s} reaches back to {middle}, where the line was before the clear");
                }
            }

            // And the title clears it all again
            _manager.ReturnToMenu();
            Assert.AreEqual(0, _tracks.SegmentCount, "the title should show clean snow");
            yield return null;
            Assert.AreEqual(0, ReadDrawn(), "nothing should be drawn at the title");

            _tracks.CloseStroke(stroke);
        }

        /// <summary>Start a run (it clears the snow and puts the rider on the start line) and push off.</summary>
        private IEnumerator SetOff()
        {
            _manager.StartRun(GameMode.Standard);
            Assert.AreEqual(0, _tracks.SegmentCount, "a run should start on clean snow");
            _physics.ApplyBoost(RideSpeed);
            yield return null;
        }

        /// <summary>Pause the run (the rider and the board stop) and let the last marks reach the mesh.</summary>
        private IEnumerator HoldStill()
        {
            _manager.PauseGame();
            yield return null;
        }

        private IEnumerator UntilGrounded(float seconds)
        {
            float until = Time.time + seconds;
            while (!_physics.IsGrounded && Time.time < until) yield return null;
        }

        // A straight line down the slope at x = 4, marked every half metre
        private void Line(int stroke, float fromZ, float toZ)
        {
            for (float z = fromZ; z <= toZ + 0.001f; z += 0.5f)
            {
                _tracks.Mark(stroke, new Vector3(4f, 0f, z), 0f, TrackKind.Slide, 0.6f, 0.8f, TrackProfile.SlideLife, true);
            }
        }

        private void Print(Vector3 at)
        {
            _tracks.Stamp(at, 0f, 0.56f, 0.32f, TrackKind.Print, 0.9f, TrackProfile.PrintLife);
        }

        private Mesh TrackMesh()
        {
            MeshFilter filter = _tracksObject.GetComponentInChildren<MeshFilter>();
            Assert.IsNotNull(filter, "the marks should have their mesh");
            return filter.sharedMesh;
        }

        /// <summary>Read the drawn segments back from the mesh into _vertices; returns how many are drawn.</summary>
        private int ReadDrawn()
        {
            Mesh mesh = TrackMesh();
            SubMeshDescriptor range = mesh.GetSubMesh(0);
            int segments = range.vertexCount / TrackRing.VerticesPerSegment;
            Assert.AreEqual(segments * TrackRing.IndicesPerSegment, range.indexCount,
                "each drawn segment should be four quads across");
            mesh.GetVertices(_vertices);
            return segments;
        }

        // The middle point of a segment's first (end false) or last cross-section
        private Vector3 Middle(int segment, bool end)
        {
            int section = segment * TrackRing.VerticesPerSegment + (end ? TrackProfile.Across : 0);
            return _vertices[section + TrackProfile.Across / 2];
        }

        // The pen lays a cross-section at least every TrackPen.MaxSpacing: a longer segment joins two lines
        private void AssertNoLongSegments(int segments)
        {
            for (int s = 0; s < segments; s++)
            {
                Vector3 a = Middle(s, false);
                Vector3 b = Middle(s, true);
                float length = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                Assert.LessOrEqual(length, TrackPen.MaxSpacing + 0.05f, $"segment {s} runs from {a} to {b}: it joins two lines");
            }
        }

        // Every drawn point lies on the snow's collider: not under it, and no more than 3 cm above it
        private void AssertOnTheSnow(int segments)
        {
            Assert.Greater(segments, 0, "something should be drawn");
            Physics.SyncTransforms();

            float lowest = float.MaxValue;
            float highest = float.MinValue;
            int points = segments * TrackRing.VerticesPerSegment;
            for (int i = 0; i < points; i++)
            {
                Vector3 point = _vertices[i];
                Assert.IsTrue(SnowUnder(point, out float snow), $"point {i} at {point} is not over the snow");
                lowest = Mathf.Min(lowest, point.y - snow);
                highest = Mathf.Max(highest, point.y - snow);
            }

            Assert.GreaterOrEqual(lowest, 0f, "a mark dips under the snow");
            Assert.LessOrEqual(highest, MostAbove, "a mark floats above the snow");
        }

        // The top of the snow's collider under a point (the chunks only, not the rider)
        private bool SnowUnder(Vector3 point, out float height)
        {
            height = float.MinValue;
            bool found = false;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 3f, Vector3.down, _hits, 20f, ~0,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = _hits[i].collider;
                if (collider == null || collider.GetComponent<TerrainChunk>() == null) continue;
                height = Mathf.Max(height, _hits[i].point.y);
                found = true;
            }
            return found;
        }
    }
}
