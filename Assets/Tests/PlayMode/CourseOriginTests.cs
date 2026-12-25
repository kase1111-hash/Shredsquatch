using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Film;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Sasquatch;
using Shredsquatch.Terrain;
using Shredsquatch.Toys;
using Shredsquatch.Tracks;
using Shredsquatch.Tricks;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The world moving back under a long run (CourseOrigin, CourseOriginShifter), on a mountain and
    /// a rider built in code: the course is the same wherever the world's origin is, a ride past
    /// 100 km goes as it would have without the move, a move shows nothing (the rider, the view, the
    /// marks in the snow, the ribbons and particles all keep their places on the snow), and a new run
    /// and the title put the world back. Every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class CourseOriginTests
    {
        private const float Frame = 1f / 60f;
        private const float StartZ = 40f;
        private const float RideSpeed = 12f;    // m/s
        private const double Far = 104500.0;    // a course z past 100 km

        private readonly List<Object> _made = new List<Object>();
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private HashSet<GameObject> _before;
        // The player's own progress: a run of 98 km here must not count as theirs
        private static readonly string[] Kept = { "PlayerProgress", "Achievements", "LocalLeaderboard", "RunTape" };

        private readonly Dictionary<string, string> _savedPrefs = new Dictionary<string, string>();
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private PlayerController _player;
        private SnowTrackSystem _tracks;
        private CourseOriginShifter _shifter;
        private Transform _camera;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            CourseOrigin.Reset();
            _savedPrefs.Clear();
            foreach (string key in Kept)
            {
                if (PlayerPrefs.HasKey(key)) _savedPrefs[key] = PlayerPrefs.GetString(key);
            }
            _before = new HashSet<GameObject>(Roots());
            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _savedThirdPerson = GameSettings.ThirdPerson;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CourseOrigin.Reset();
            foreach (Object o in _made)
            {
                if (o != null) Object.Destroy(o);
            }
            _made.Clear();

            // Everything a scene build made (not the engine's own "[...]" objects)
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

        #region The same course

        [UnityTest]
        public IEnumerator TheCourse_IsTheSame_WhereverTheOriginIs()
        {
            // The glacier, the town and the groomed runs, all past 100 km
            foreach (CourseSection section in new[] { CourseSection.Glacier, CourseSection.Town, CourseSection.Mountain })
            {
                double at = section == CourseSection.Mountain
                    ? 5400.0
                    : CourseMap.SectionStart(section, 16) + 500.0;

                Course near = null, far = null;
                yield return ReadCourse(at, 0.0, c => near = c);
                yield return ReadCourse(at, CourseOriginMath.OffsetZFor(at), c => far = c);

                Assert.Greater(near.Heights.Count, 100, section + ": the ground is loaded");
                Assert.AreEqual(near.Heights.Count, far.Heights.Count);
                for (int i = 0; i < near.Heights.Count; i++)
                {
                    // At offset 0 a float is good to 8 mm out there: the ice cut's walls are steep
                    Assert.AreEqual(near.Heights[i], far.Heights[i], 0.1, section + " height " + i);
                }
                Assert.AreEqual(near.Ice, far.Ice, 3, section + ": ice under the same places");
                if (section == CourseSection.Glacier) Assert.Greater(far.Ice, 0, "there is ice on the glacier");
                Assert.AreEqual(near.Chunks, far.Chunks, section + ": the same chunks");
                AssertLinesIn(near.Lines, far.Lines, section + ": a grind line missing with the world moved");
                AssertLinesIn(far.Lines, near.Lines, section + ": a grind line there only with the world moved");
            }
        }

        // Every line of some that is well inside the place read stands in others too (x, course z)
        private static void AssertLinesIn(List<Vector2> some, List<Vector2> others, string what)
        {
            foreach (Vector2 line in some)
            {
                if (Mathf.Abs(line.x) > 100f || Mathf.Abs(line.y) > 100f) continue;
                float nearest = float.MaxValue;
                foreach (Vector2 other in others) nearest = Mathf.Min(nearest, (line - other).magnitude);
                Assert.Less(nearest, 0.1f, what + " at " + line);
            }
        }

        private sealed class Course
        {
            public readonly List<double> Heights = new List<double>();
            public readonly List<Vector2> Lines = new List<Vector2>();     // x and metres down from the place read
            public int Ice;
            public int Chunks;
        }

        // The course round (0, courseZ), read with the world's origin at offset
        private IEnumerator ReadCourse(double courseZ, double offset, System.Action<Course> done)
        {
            CourseOrigin.Reset();
            CourseOrigin.Shift(offset, CourseOriginMath.OffsetYFor(offset));

            var rider = Make(new GameObject("Player"));
            rider.transform.position = new Vector3(0f, 0f, CourseOrigin.WorldZ(courseZ));
            var ground = Make(new GameObject("TerrainGenerator"));
            TerrainGenerator terrain = ground.AddComponent<TerrainGenerator>();
            ShortReach(terrain);
            terrain.SetPlayerReference(rider.transform);
            terrain.GenerateInitialChunks();
            Physics.SyncTransforms();
            yield return null;

            var course = new Course { Chunks = terrain.LoadedChunkCount };
            for (int row = -10; row <= 10; row++)
            {
                for (int side = -10; side <= 10; side++)
                {
                    float x = side * 11.3f;
                    float z = CourseOrigin.WorldZ(courseZ + row * 11.7);
                    if (!terrain.TryGetSurfaceHeight(x, z, out float height)) continue;
                    course.Heights.Add(CourseOrigin.CourseY(height));
                    if (terrain.IsDrawnAsIce(x, z)) course.Ice++;
                }
            }

            var lines = new List<GrindSurface>();
            GrindLineIndex.Query(rider.transform.position, 150f, lines);
            foreach (GrindSurface line in lines)
            {
                if (line == null) continue;
                Vector3 p = line.transform.position;
                course.Lines.Add(new Vector2(p.x, (float)(CourseOrigin.CourseZ(p.z) - courseZ)));
            }
            done(course);

            Object.Destroy(ground);
            Object.Destroy(rider);
            yield return null;
        }

        #endregion

        #region The ride

        [UnityTest]
        public IEnumerator TheSameLine_RidesTheSame_AtOffsetZero_AndPast100Km()
        {
            yield return BuildRide(false);
            _manager.StartRun(GameMode.Standard);
            yield return null;

            // Past 100 km, with the world moved to suit
            _shifter.MoveCourseTo(Far);
            Assert.AreEqual(CourseOriginMath.OffsetZFor(Far), CourseOrigin.OffsetZ);
            Assert.Less(_rider.transform.position.z, (float)CourseOriginMath.ShiftAt);
            double startZ = CourseOrigin.CourseZ(_rider.transform.position.z);
            float startX = _rider.transform.position.x;
            Assert.AreEqual(Far, startZ, 40.0, "put down where it was asked, or on open snow near it");

            var moved = new List<Vector3>();
            yield return Ride(startX, startZ, moved);

            // The run began where it began: the whole way down counts
            Assert.AreEqual((CourseOrigin.CourseZ(_rider.transform.position.z) - StartZ) / 1000.0,
                _manager.CurrentRun.Distance, 0.01, "distance is the course's");

            // The same line again with the world where it began (and nothing to move it back)
            Object.DestroyImmediate(_shifter.gameObject);
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ, "the shifter puts the world back as it goes");
            Physics.SyncTransforms();
            var still = new List<Vector3>();
            yield return Ride(startX, startZ, still);

            Assert.AreEqual(still.Count, moved.Count);
            for (int i = 0; i < still.Count; i++)
            {
                Vector3 a = still[i], b = moved[i];
                Assert.AreEqual(a.x, b.x, 1.5f, "across the slope, sample " + i);
                Assert.AreEqual(a.y, b.y, 1.5f, "down the slope, sample " + i);
                Assert.AreEqual(a.z, b.z, 1.5f, "speed, sample " + i);
            }
            Assert.Greater(moved[moved.Count - 1].y, 25f, "the rider rode");
        }

        // Three seconds straight down from (x, courseZ): samples of x, metres down the course and speed
        private IEnumerator Ride(float x, double courseZ, List<Vector3> samples)
        {
            float z = CourseOrigin.WorldZ(courseZ);
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float ground), "the start is on loaded snow");
            _player.StartFrom(new Vector3(x, ground + 0.1f, z), Quaternion.identity);
            _physics.ApplyBoost(RideSpeed);
            for (int i = 1; i <= 180; i++)
            {
                yield return null;
                if (i % 30 != 0) continue;
                Vector3 p = _rider.transform.position;
                samples.Add(new Vector3(p.x, (float)(CourseOrigin.CourseZ(p.z) - courseZ), _physics.CurrentSpeed));
            }
        }

        [UnityTest]
        public IEnumerator RidingPastTheLimit_MovesTheWorld_AndNothingShows()
        {
            yield return BuildRide(true);
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _shifter.MoveCourseTo(CourseOriginMath.ShiftAt - 25.0);
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ);
            yield return null;
            _physics.ApplyBoost(RideSpeed);
            for (int i = 0; i < 20; i++) yield return null;

            double lastZ = CourseOrigin.CourseZ(_rider.transform.position.z);
            double lastY = CourseOrigin.CourseY(_rider.transform.position.y);
            Vector3 lastView = _camera.position - _rider.transform.position;
            float lastSpeed = _physics.CurrentSpeed;
            float lastDistance = _manager.CurrentRun.Distance;
            int lastMarks = _tracks.SegmentCount;
            int after = 0;
            for (int i = 0; i < 1200 && after < 30; i++)
            {
                yield return null;
                Vector3 p = _rider.transform.position;
                double z = CourseOrigin.CourseZ(p.z), y = CourseOrigin.CourseY(p.y);
                Vector3 view = _camera.position - p;
                string when = "frame " + i + ", world z " + p.z;

                Assert.That(z - lastZ, Is.InRange(-0.05, 1.0), "down the course a step at a time, " + when);
                Assert.AreEqual(lastY, y, 0.6, "height on the course, " + when);
                Assert.AreEqual(lastSpeed, _physics.CurrentSpeed, 1.5f, "speed, " + when);
                Assert.Less((view - lastView).magnitude, 0.5f, "the view from behind the rider, " + when);
                Assert.GreaterOrEqual(_manager.CurrentRun.Distance, lastDistance, "distance, " + when);
                Assert.GreaterOrEqual(_tracks.SegmentCount, lastMarks, "the marks in the snow, " + when);

                lastZ = z;
                lastY = y;
                lastView = view;
                lastSpeed = _physics.CurrentSpeed;
                lastDistance = _manager.CurrentRun.Distance;
                lastMarks = _tracks.SegmentCount;
                if (CourseOrigin.OffsetZ > 0.0) after++;
            }

            Assert.AreEqual(CourseOriginMath.Step, CourseOrigin.OffsetZ, "the world moved one step");
            Assert.Less(_rider.transform.position.z, 1500f, "and the rider is back near its origin");
            Assert.Less(Mathf.Abs(_rider.transform.position.y), 400f, "in height too");
        }

        [UnityTest]
        public IEnumerator AMove_TakesEveryRememberedPlaceWithIt()
        {
            yield return BuildRide(false);
            _manager.StartRun(GameMode.Standard);
            _physics.ApplyBoost(RideSpeed);
            for (int i = 0; i < 90; i++) yield return null;
            _manager.PauseGame();       // the shifter waits, and so does everything that moves
            yield return null;

            TrailRenderer trail = Make(new GameObject("Trail")).AddComponent<TrailRenderer>();
            trail.time = 100f;
            trail.emitting = false;
            Vector3 here = _rider.transform.position;
            for (int i = 0; i < 5; i++) trail.AddPosition(here + new Vector3(i, 0f, 0f));

            ParticleSystem particles = Make(new GameObject("Particles")).AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            particles.transform.position = here;
            particles.Emit(20);

            SnowDust dust = Make(new GameObject("SnowDust")).AddComponent<SnowDust>();
            dust.Puff(here, Vector3.zero, 3, 1f, 1f);

            var boardTrail = new TrailFx(0, false);
            boardTrail.Show(Cosmetics.Trail(BoardTrailType.Fire));
            for (int i = 0; i < 5; i++)
            {
                boardTrail.Step(new TrailFrame
                {
                    At = new Vec3(here.x, here.y, here.z + i),
                    Travel = new Vec3(0f, 0f, 1f),
                    Side = new Vec3(1f, 0f, 0f),
                    Up = Vec3.Up,
                    Laying = true
                }, null, 0.1f);
            }

            GameObject box = Make(new GameObject("Line"));
            box.transform.position = here + new Vector3(0f, 0f, 30f);
            GrindSurface line = box.AddComponent<GrindSurface>();
            line.IsLine = true;
            line.LocalPoints = new[] { Vector3.zero, new Vector3(0f, 0f, 10f) };
            GrindLineIndex.Register(line);

            var beastBody = Make(new GameObject("Sasquatch"));
            beastBody.transform.position = here - new Vector3(0f, 0f, 70f);
            beastBody.AddComponent<SasquatchAI>();
            yield return null;

            // Where everything is from the rider's feet
            int marks = ReadMarks();
            Assert.Greater(marks, 0, "the board left a line");
            here = _rider.transform.position;
            Vector3 mark = _vertices[0] - here;
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(here.x, here.z, out float snow));
            Vector3 beast = beastBody.transform.position - here;
            var trailPoints = new Vector3[5];
            int trailCount = trail.GetPositions(trailPoints);
            Assert.GreaterOrEqual(trailCount, 5);
            var bits = new ParticleSystem.Particle[20];
            Assert.AreEqual(20, particles.GetParticles(bits));
            Vector3 trailFrom = trailPoints[0] - here, bitFrom = bits[7].position - here;
            Assert.IsTrue(dust.TryNewest(out Vector3 puff));
            Vector3 puffFrom = puff - here;
            Assert.Greater(boardTrail.Path.Count, 3);
            Vector3 laidFrom = Laid() - here;

            Vector3 Laid()
            {
                Vec3 at = boardTrail.Path.At(2).At;
                return new Vector3(at.X, at.Y, at.Z);
            }

            void Moved(string when)
            {
                Vector3 now = _rider.transform.position;
                Assert.IsTrue(_terrain.TryGetSurfaceHeight(now.x, now.z, out float snowNow), when + ": the snow is still loaded");
                Assert.AreEqual(here.y - snow, now.y - snowNow, 0.01f, when + ": the rider over the snow");
                Assert.IsTrue(SnowUnder(now, out float solid), when + ": the snow's collider");
                Assert.AreEqual(snowNow, solid, 0.1f, when + ": the snow's collider");
                Assert.AreEqual(marks, ReadMarks());
                AssertNear(mark, _vertices[0] - now, when + ": the marks");
                AssertNear(beast, beastBody.transform.position - now, when + ": the Sasquatch");
                trail.GetPositions(trailPoints);
                AssertNear(trailFrom, trailPoints[0] - now, when + ": a ribbon");
                particles.GetParticles(bits);
                AssertNear(bitFrom, bits[7].position - now, when + ": a particle");
                Assert.IsTrue(dust.TryNewest(out puff));
                AssertNear(puffFrom, puff - now, when + ": a puff of dust");
                AssertNear(laidFrom, Laid() - now, when + ": the board's trail");
            }

            // The trail's, the particles' and the line's owners move them, as every owner in the game does
            void Follow(Vector3 delta)
            {
                WorldShift.Move(trail, delta);
                WorldShift.Move(particles, delta);
                box.transform.position += delta;
                boardTrail.Shift(delta);
            }
            CourseOrigin.Shifted += Follow;
            try
            {
                CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
                Physics.SyncTransforms();
                Assert.AreEqual(here.z - (float)CourseOriginMath.Step, _rider.transform.position.z, 0.001f);
                Moved("moved");

                var found = new List<GrindSurface>();
                GrindLineIndex.Query(box.transform.position, 5f, found);
                Assert.IsTrue(found.Contains(line), "the line is found where it is now");

                CourseOrigin.Reset();
                Physics.SyncTransforms();
                Assert.AreEqual(here.z, _rider.transform.position.z, 0.001f);
                Moved("moved back");
            }
            finally
            {
                CourseOrigin.Shifted -= Follow;
                GrindLineIndex.Unregister(line);
                boardTrail.Dispose();
            }
        }

        [UnityTest]
        public IEnumerator AMove_TakesTheTownsTrafficAndSignalsWithIt()
        {
            // Beside street 0's second crossing in Hollypine, in a paused run
            double crossing = TownLayout.TownStart(0) + TownLayout.CrossingV(1);
            _manager = Make(new GameObject("GameManager")).AddComponent<GameManager>();
            yield return null;
            _terrain = Make(new GameObject("TerrainGenerator")).AddComponent<TerrainGenerator>();
            ShortReach(_terrain);
            float x = (float)TownLayout.StreetCentreX(42, 0, 0) + 10f, z = (float)crossing - 40f;
            _rider = Make(new GameObject("Player"));
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(x, 0f, z);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float snow));
            AddRider(new Vector3(x, snow + 0.05f, z));
            _manager.SetPlayerReference(_rider.transform);
            Transform eye = Make(new GameObject("MainCamera") { tag = "MainCamera" }).AddComponent<Camera>().transform;
            eye.position = new Vector3(x - 10f, snow + 6f, z - 10f);    // from the start: the lamps look for their crossings now and then

            GameObject modes = Make(new GameObject("GameModes"));
            TownTraffic traffic = modes.AddComponent<TownTraffic>();
            StreetSignalLamps lamps = modes.AddComponent<StreetSignalLamps>();
            traffic.SetPlayer(_rider);
            traffic.SetTerrain(_terrain);
            lamps.SetPlayer(_rider);
            lamps.SetTerrain(_terrain);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _player.TeleportTo(new Vector3(x, snow + 0.05f, z), Quaternion.identity);
            eye.SetParent(_rider.transform, true);
            yield return null;
            traffic.Sim.Launch(0, 0, 1, VehicleKind.Car, z + 20f, 8f);
            yield return null;
            yield return null;
            _manager.PauseGame();
            yield return null;

            var bodies = new Dictionary<Transform, Vector3>();
            foreach (Transform body in modes.transform)
            {
                if (body.gameObject.activeSelf) bodies[body] = body.position;
            }
            Assert.Greater(bodies.Count, 0, "a car on the street");
            Assert.IsTrue(lamps.Renderer != null && lamps.Renderer.enabled, "lit signals");
            Mesh drawn = lamps.Renderer.GetComponent<MeshFilter>().sharedMesh;
            drawn.GetVertices(_vertices);
            Vector3 lamp = _vertices[0];
            float gap = traffic.Sim.NearestDistance(_rider.transform.position.x, _rider.transform.position.z);

            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            var delta = new Vector3(0f, -(float)CourseOriginMath.OffsetYFor(CourseOriginMath.Step), -(float)CourseOriginMath.Step);
            foreach (KeyValuePair<Transform, Vector3> pair in bodies) AssertNear(pair.Value + delta, pair.Key.position, "a car");
            drawn.GetVertices(_vertices);
            AssertNear(lamp + delta, _vertices[0], "a lamp");
            Vector3 now = _rider.transform.position;
            Assert.AreEqual(gap, traffic.Sim.NearestDistance(now.x, now.z), 0.05f, "and the traffic itself knows");

            // Looked for afresh in the moved world, the lamps are in the same places
            for (float until = Time.unscaledTime + StreetSignalLamps.LookEvery + 0.1f; Time.unscaledTime < until;) yield return null;
            yield return null;
            Assert.IsTrue(lamps.Renderer.enabled);
            drawn.GetVertices(_vertices);
            float nearest = float.MaxValue;     // not always the first: more snow, and with it a farther crossing, may be there by now
            int inUse = drawn.GetSubMesh(0).vertexCount;    // past them the buffer holds whatever was in the memory, no numbers too
            for (int i = 0; i < inUse; i++) nearest = Mathf.Min(nearest, (lamp + delta - _vertices[i]).magnitude);
            Assert.Less(nearest, 0.05f, "the crossing is found again where it is now");
            _manager.ResumeGame();
        }

        [UnityTest]
        public IEnumerator AMove_TakesTheFogInTheHollowsWithIt()
        {
            _manager = Make(new GameObject("GameManager")).AddComponent<GameManager>();
            Transform eye = Make(new GameObject("MainCamera") { tag = "MainCamera" }).AddComponent<Camera>().transform;
            eye.position = new Vector3(0f, 2.7f, 0f);
            Transform chunk = Make(new GameObject("Chunk")).transform;
            var fog = Make(new GameObject("Fog")).AddComponent<FogWisps>();
            fog.Add(chunk, new[] { new FogWispSpot { X = 2f, Z = 40f, Strength = 1f, Id = 11 } });
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _manager.PauseGame();
            yield return null;
            yield return null;
            Assert.IsTrue(fog.Renderer.enabled);
            Mesh drawn = fog.Renderer.GetComponent<MeshFilter>().sharedMesh;
            drawn.GetVertices(_vertices);
            Vector3 puff = _vertices[0];

            // At once, before it is next drawn, and where it belongs when it is
            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            var delta = new Vector3(0f, -(float)CourseOriginMath.OffsetYFor(CourseOriginMath.Step), -(float)CourseOriginMath.Step);
            drawn.GetVertices(_vertices);
            AssertNear(puff + delta, _vertices[0], "a puff of fog");
            chunk.position += delta;
            eye.position += delta;
            yield return null;
            drawn.GetVertices(_vertices);
            AssertNear(puff + delta, _vertices[0], "a puff of fog, drawn again");
            _manager.ResumeGame();
        }

        [UnityTest]
        public IEnumerator AMove_TakesTheResortsSignsAndSplashesWithIt()
        {
            // On a pavement of the mountain resort, in a paused run, a sign just knocked flat and a board's splash in the air
            var signs = new List<ResortSign>();
            double top = ResortLayout.Start(0);
            ResortLayout.SignsInRect(42, -20, top + 200, 20, top + 300, signs);
            Assert.Greater(signs.Count, 0);
            float x = (float)signs[0].X, z = (float)signs[0].Z - 6f;
            _manager = Make(new GameObject("GameManager")).AddComponent<GameManager>();
            yield return null;
            _terrain = Make(new GameObject("TerrainGenerator")).AddComponent<TerrainGenerator>();
            ShortReach(_terrain);
            _rider = Make(new GameObject("Player"));
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(x, 0f, z);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float snow));
            AddRider(new Vector3(x, snow + 0.05f, z));
            _manager.SetPlayerReference(_rider.transform);
            GameObject modes = Make(new GameObject("GameModes"));
            FoldingSigns folding = modes.AddComponent<FoldingSigns>();
            folding.SetPlayer(_rider);
            folding.SetTerrain(_terrain);
            var water = new HotSpringWater(_terrain.PlainMaterial);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return null;
            _player.TeleportTo(new Vector3(x, snow + 0.05f, z), Quaternion.identity);
            for (int i = 0; i < 100; i++)
            {
                _physics.ResetMotion();
                yield return null;
            }

            FoldingSign hit = null;
            foreach (FoldingSign one in modes.GetComponentsInChildren<FoldingSign>())
            {
                if (Vector2.Distance(new Vector2(one.transform.position.x, one.transform.position.z), new Vector2(x, z + 6f)) < 0.1f) hit = one;
            }
            Assert.IsNotNull(hit, "the sign stands there");
            Assert.IsTrue(hit.OnShot(new ShotInfo(AmmoKind.Pellet, hit.transform.position, Vector3.back, Vector3.forward, 20f, Color.white, _rider.transform.position)));
            water.Splash(new Vector3(x, snow, z), 1f);
            water.Step(0.1f);
            Transform splash = GameObject.Find("HotSpringWater/Splash").transform;
            yield return null;
            _manager.PauseGame();
            yield return null;

            var bodies = new Dictionary<Transform, Vector3>();
            foreach (FoldingSign one in modes.GetComponentsInChildren<FoldingSign>()) bodies[one.transform] = one.transform.position;
            Assert.Greater(bodies.Count, 1);
            Vector3 thrown = splash.position;
            double offsetY = CourseOriginMath.OffsetYFor(CourseOriginMath.Step);
            var delta = new Vector3(0f, -(float)offsetY, -(float)CourseOriginMath.Step);
            CourseOrigin.Shifted += water.Shift;
            try
            {
                CourseOrigin.Shift(CourseOriginMath.Step, offsetY);
            }
            finally
            {
                CourseOrigin.Shifted -= water.Shift;
            }
            foreach (KeyValuePair<Transform, Vector3> pair in bodies) AssertNear(pair.Value + delta, pair.Key.position, "a sign");
            AssertNear(thrown + delta, splash.position, "a splash");

            // The one that was falling goes on falling where it is now
            _manager.ResumeGame();
            for (int i = 0; i < 60; i++)
            {
                _physics.ResetMotion();
                yield return null;
            }
            Assert.Less((hit.transform.position - bodies[hit.transform] - delta).magnitude, 4f, "it came to rest near by");
            Assert.AreEqual(bodies.Count, folding.Out, "and none was put out twice");
            water.Destroy();
        }

        [UnityTest]
        public IEnumerator AMove_TakesTheLightShowsLampsWithIt()
        {
            // On the drive of the first light show, with its chunk built and the giant tree still far ahead
            double at = CourseMap.SectionStart(CourseSection.LightShow, 0) + 60.0;
            float x = (float)LightShowLayout.DriveX(42, 0, at), z = (float)at;
            _terrain = Make(new GameObject("TerrainGenerator")).AddComponent<TerrainGenerator>();
            ShortReach(_terrain);
            _rider = Make(new GameObject("Player"));
            _rider.transform.position = new Vector3(x, 0f, z);
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(x, z, out float snow));
            Transform eye = Make(new GameObject("MainCamera") { tag = "MainCamera" }).AddComponent<Camera>().transform;
            eye.position = new Vector3(x, snow + 2.5f, z);
            eye.rotation = Quaternion.LookRotation(new Vector3(0f, -0.16f, 1f));
            eye.SetParent(_rider.transform, true);

            LightShowLamps lamps = Make(new GameObject("GameModes")).AddComponent<LightShowLamps>();
            lamps.SetTerrain(_terrain);
            yield return null;
            yield return null;
            Assert.Greater(lamps.TreeCount, 0, "the giant tree ahead");
            Assert.IsTrue(lamps.Renderer != null && lamps.Renderer.enabled);
            Mesh drawn = lamps.Renderer.GetComponent<MeshFilter>().sharedMesh;
            drawn.GetVertices(_vertices);
            Vector3 lamp = _vertices[0];

            // The tree's star is drawn first. In the same frame it is where the world went; looked for afresh, still there
            CourseOrigin.Shift(CourseOriginMath.Step, CourseOriginMath.OffsetYFor(CourseOriginMath.Step));
            var delta = new Vector3(0f, -(float)CourseOriginMath.OffsetYFor(CourseOriginMath.Step), -(float)CourseOriginMath.Step);
            drawn.GetVertices(_vertices);
            AssertNear(lamp + delta, _vertices[0], "a lamp");
            _rider.transform.position += delta;
            yield return new WaitForSecondsRealtime(0.7f);
            yield return null;
            Assert.Greater(lamps.TreeCount, 0);
            drawn.GetVertices(_vertices);
            Assert.Less((lamp + delta - _vertices[0]).magnitude, 0.5f, "the tree is found again where it is now");
        }

        [UnityTest]
        [Timeout(300000)]
        public IEnumerator TheClosingFilm_RidesOnWhereItWas()
        {
            yield return BuildRide(true);
            _rider.AddComponent<RiderAnimator>();
            yield return null;
            _manager.StartRun(GameMode.Standard, Difficulty.Extreme);
            yield return null;
            _manager.EndRun(RunEndReason.Coffee);
            Assert.IsTrue(SasquatchFilmDirector.Play(_manager));
            SasquatchFilmDirector film = SasquatchFilmDirector.Instance;
            for (int i = 0; i < 60 * 60 && !film.IsRolling; i++) yield return null;
            Assert.IsTrue(film.IsRolling, "it began");
            for (int i = 0; i < 60; i++) yield return null;
            Vector3 feet = film.Feet;
            Vector3 eye = _camera.position;
            int reels = film.Reels;

            double dz = CourseOriginMath.Step, dy = CourseOriginMath.OffsetYFor(CourseOrigin.OffsetZ + dz) - CourseOrigin.OffsetY;
            var delta = new Vector3(0f, -(float)dy, -(float)dz);
            CourseOrigin.Shift(dz, dy);
            Physics.SyncTransforms();
            AssertNear(feet + delta, film.Feet, "the Sasquatch");
            yield return null;
            Assert.Less((feet + delta - film.Feet).magnitude, 1f, "and a frame later it is a frame further");
            Assert.Less((eye + delta - _camera.position).magnitude, 1f, "with the camera on it");
            Assert.AreEqual(reels, film.Reels, "without a cut");
            _manager.EndFilm();
            Assert.AreEqual(GameState.GameOver, _manager.CurrentState);
        }

        // The top of the snow's collider under a point (the chunks only, not the rider)
        private bool SnowUnder(Vector3 point, out float height)
        {
            height = float.MinValue;
            int count = Physics.RaycastNonAlloc(point + Vector3.up * 3f, Vector3.down, _hits, 20f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_hits[i].collider == null || _hits[i].collider.GetComponent<TerrainChunk>() == null) continue;
                height = Mathf.Max(height, _hits[i].point.y);
            }
            return height > float.MinValue;
        }

        private static void AssertNear(Vector3 expected, Vector3 actual, string what)
        {
            Assert.Less((expected - actual).magnitude, 0.01f, what + " was " + expected + " from the rider and is " + actual);
        }

        // The marks as drawn, into _vertices; how many vertices are in use
        private int ReadMarks()
        {
            MeshFilter filter = _tracks.GetComponentInChildren<MeshFilter>();
            Assert.IsNotNull(filter, "the marks have their mesh");
            filter.sharedMesh.GetVertices(_vertices);
            return filter.sharedMesh.GetSubMesh(0).vertexCount;
        }

        #endregion

        #region A new run and the title

        [UnityTest]
        public IEnumerator ARestart_AndTheTitle_PutTheWorldBack()
        {
            // This test is about the origin: the many systems a scene build starts may complain
            // about what a test scene lacks
            LogAssert.ignoreFailingMessages = true;

            // The scene's own first ground, off to the side here
            var startingGround = new GameObject("StartingGround");
            startingGround.transform.position = new Vector3(3000f, 0f, 0f);
            var startingCollider = startingGround.AddComponent<BoxCollider>();

            _manager = new GameObject("GameManager").AddComponent<GameManager>();
            _terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            ShortReach(_terrain);
            AddRider(new Vector3(0f, _terrain.ModelledGroundHeight(0f, 0f) + 0.05f, 0f));
            yield return null;

            var scene = new GameObject("SceneInitializer");
            scene.SetActive(false);
            SceneInitializer init = scene.AddComponent<SceneInitializer>();
            SetField(init, "_initializeSasquatch", false);
            scene.SetActive(true);
            yield return null;
            yield return null;

            _shifter = CourseOriginShifter.Instance;
            Assert.IsNotNull(_shifter, "the scene build makes the shifter");

            // A restart from far down the mountain
            _manager.StartRun(GameMode.Standard);
            yield return null;
            yield return GoFar(startingCollider);
            _manager.StartRun(GameMode.Standard);
            AssertAtTheStart(startingCollider, "restarted");
            Assert.AreEqual(0f, _manager.CurrentRun.Distance, "a new run has gone nowhere yet");
            yield return null;
            yield return null;
            Assert.Less(_manager.CurrentRun.Distance, 0.01f, "nor a moment later");
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ);

            // The title from as far down, and the run after it
            yield return GoFar(startingCollider);
            _manager.ReturnToMenu();
            Assert.AreEqual(GameState.MainMenu, _manager.CurrentState);
            AssertAtTheStart(startingCollider, "at the title");
            yield return null;
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ, "the title leaves the world alone");
            _manager.StartRun(GameMode.Standard);
            Assert.AreEqual(0f, _manager.CurrentRun.Distance);
            yield return null;
            Assert.Less(_manager.CurrentRun.Distance, 0.01f, "the run after the title starts at 0");
        }

        private IEnumerator GoFar(Collider startingGround)
        {
            _shifter.MoveCourseTo(98304.0 + 400.0);
            Assert.AreEqual(98304.0, CourseOrigin.OffsetZ);
            Assert.Less(CourseOrigin.OffsetY, -10000.0);
            Assert.IsFalse(startingGround.enabled, "the scene's first ground is not down here");
            yield return null;
            Assert.AreEqual(98.6f, _manager.CurrentRun.Distance, 0.3f);
        }

        private void AssertAtTheStart(Collider startingGround, string when)
        {
            Assert.AreEqual(0.0, CourseOrigin.OffsetZ, when);
            Assert.AreEqual(0.0, CourseOrigin.OffsetY, when);
            Assert.IsTrue(startingGround.enabled, when + ": the scene's first ground is back");

            Vector3 feet = _rider.transform.position;
            Assert.Less(Vector3.Distance(_player.SpawnPosition, feet), 0.01f, when + ": on the start line");
            Assert.IsTrue(_terrain.TryGetGroundHeight(feet.x, feet.z, out float ground), when + ": ground under the rider");
            Assert.That(feet.y - ground, Is.InRange(-0.2f, 2f), when + ": standing on it");
        }

        #endregion

        #region Building

        // A mountain (bare: no kickers, trees or sections), a rider on its start line and the shifter
        private IEnumerator BuildRide(bool withView)
        {
            _manager = Make(new GameObject("GameManager")).AddComponent<GameManager>();
            yield return null;

            _rider = Make(new GameObject("Player"));
            _rider.tag = "Player";
            _rider.transform.position = new Vector3(0f, 0f, StartZ);

            _terrain = Make(new GameObject("TerrainGenerator")).AddComponent<TerrainGenerator>();
            ShortReach(_terrain);
            _terrain.Features.Enabled = false;
            _terrain.SetPlayerReference(_rider.transform);
            _terrain.GenerateInitialChunks();
            Assert.IsTrue(_terrain.TryGetSurfaceHeight(0f, StartZ, out float ground), "the start is on loaded snow");
            AddRider(new Vector3(0f, ground + 0.05f, StartZ));
            _manager.SetPlayerReference(_rider.transform);

            if (withView)
            {
                GameSettings.ThirdPerson = true;
                var holder = new GameObject("CameraHolder");
                holder.transform.SetParent(_rider.transform, false);
                holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                var eye = new GameObject("MainCamera");
                eye.transform.SetParent(holder.transform, false);
                eye.AddComponent<Camera>();
                _camera = eye.transform;
                holder.AddComponent<FirstPersonCamera>();
            }

            _tracks = Make(new GameObject("SnowTracks")).AddComponent<SnowTrackSystem>();
            _tracks.SetTerrain(_terrain);
            _tracks.SetPlayer(_rider);

            _shifter = Make(new GameObject("CourseOriginShifter")).AddComponent<CourseOriginShifter>();
            _shifter.SetPlayer(_rider);
            _shifter.SetTerrain(_terrain);
            yield return null;
        }

        private void AddRider(Vector3 feet)
        {
            if (_rider == null)
            {
                _rider = Make(new GameObject("Player"));
                _rider.tag = "Player";
            }
            _rider.transform.position = feet;

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
        }

        // Only the chunks round the rider: the default 2 km would build a hundred or more each time
        private static void ShortReach(TerrainGenerator terrain)
        {
            SetField(terrain, "_loadDistance", 300f);
            SetField(terrain, "_unloadDistance", 700f);
            terrain.SetSeed(42);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + "." + name);
            field.SetValue(target, value);
        }

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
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
