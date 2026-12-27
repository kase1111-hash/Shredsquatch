using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// What stands past the jump gaps' ramps, on real chunks and with a whole rider: a jump at an easy pace comes down on it and is paid for it, one who
    /// only rolls off the ramp rides up its bank and over, a wall met on the way past is no wipeout, and it all goes with its chunk. Then a ride down a
    /// couloir on Hard, with landings in the middle of it and rocks coming down behind. Only the chunks asked for are built; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class JumpGapLandingTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f, Frame = 1f / 60f;
        private static readonly TerrainFeatureSettings Settings = new TerrainFeatureSettings();

        private readonly List<GameObject> _made = new List<GameObject>();
        private readonly List<RideNote> _notes = new List<RideNote>();
        private float _savedCaptureDeltaTime;
        private Keyboard _keyboard;
        private Key _held;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private JumpGapLip _lip;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private RailGrindController _grind;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _held = Key.None;
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            CourseOrigin.Reset();
            _manager = Make("GameManager").AddComponent<GameManager>();
            _notes.Clear();
            RideNews.OnNote += Note;
        }

        [TearDown]
        public override void TearDown()
        {
            RideNews.OnNote -= Note;
            // The rider first, so that its actions let go of the devices before the Input System is put back
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        private void Note(RideNote note) => _notes.Add(note);

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        #region The mountain

        private static MethodInfo Private(string name, params System.Type[] arguments)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, arguments, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        // The first ramp of a section with such a landing past it
        private static JumpGapLip Find(CourseSection section, JumpGapLandingKind kind)
        {
            for (int lane = 0; lane < 12; lane++)
            {
                foreach (JumpGapLip lip in JumpGapLips.Of(Seed, Settings, section, 0, lane)) if (lip.Landing.Kind == kind) return lip;
            }
            Assert.Fail("no " + kind + " in " + section);
            return default;
        }

        // The run, and the chunks from a little above the ramp to so far below it, with their ramps
        private IEnumerator Build(JumpGapLip lip, float below = 120f, Difficulty difficulty = Difficulty.Normal)
        {
            _lip = lip;
            // The run first: a new one clears the mountain
            _manager.StartRun(GameMode.Standard, difficulty);
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            var chunks = new HashSet<Vector2Int>();
            for (float along = -60f; along <= below; along += 20f)
            {
                double z = lip.Z + along, middle = lip.X;
                if (lip.Section == CourseSection.Couloir) middle = CourseMap.GullyCentreX(Seed, lip.Cycle, lip.Lane, z);
                for (int side = -1; side <= 1; side += 2)
                {
                    chunks.Add(new Vector2Int(Mathf.RoundToInt(((float)middle + side * 35f) / ChunkSize), Mathf.RoundToInt((float)z / ChunkSize)));
                }
            }
            MethodInfo generate = Private("GenerateChunk", typeof(Vector2Int)), carryOn = Private("JumpGaps_Continue");
            foreach (Vector2Int chunk in chunks) generate.Invoke(_terrain, new object[] { chunk });
            for (int i = 0; i < 40 * chunks.Count; i++) carryOn.Invoke(_terrain, null);
            // Without the scene's prefab a chunk is on no layer of its own
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsInactive.Include, FindObjectsSortMode.None)) chunk.gameObject.layer = ParkFeatureBuilder.GroundLayer;
            Physics.SyncTransforms();
            yield return null;
        }

        private RaycastHit Down(double along, double across = 0)
        {
            _lip.At(along, across, out double x, out double z);
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 20000f, 1 << ParkFeatureBuilder.GroundLayer, QueryTriggerInteraction.Ignore),
                "nothing under " + along);
            return hit;
        }

        private double Along => _lip.Along(_rider.transform.position.x, _rider.transform.position.z);

        private double Across => _lip.Across(_rider.transform.position.x, _rider.transform.position.z);

        private string Where => $"{Along:F1} m past the lip, {Across:F1} across, {_physics.Velocity.magnitude * 3.6f:F0} km/h";

        #endregion

        #region The rider

        private void MakeRider()
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = LayerMask.NameToLayer("Player");
            _rider.transform.position = Down(-_lip.Run - 6).point + Vector3.up * 0.1f;
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _grind = _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();
            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
        }

        // On its way at so many km/h, turned so far off the ramp's own way (degrees, to the right)
        private void Put(Vector3 at, float kmh, float turned = 0f)
        {
            float yaw = Mathf.Atan2((float)_lip.DirX, (float)_lip.DirZ) * Mathf.Rad2Deg + turned;
            Quaternion way = Quaternion.Euler(0f, yaw, 0f);
            _rider.GetComponent<PlayerController>().StartFrom(at, way);
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(kmh);
            typeof(SnowboardPhysics).GetField("_velocity", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_physics, way * Vector3.forward * (kmh / 3.6f));
        }

        private void Steer(Key key)
        {
            if (key == _held) return;
            if (_held != Key.None) Release(_keyboard[_held]);
            if (key != Key.None) Press(_keyboard[key]);
            _held = key;
        }

        // Up the ramp at this pace, and off it as after a tap or a full charge
        private IEnumerator Jump(float kmh, float force)
        {
            Put(Down(-_lip.Run - 1).point + Vector3.up * 0.1f, kmh);
            bool jumped = false;
            for (int i = 0; i < 90 && !jumped; i++)
            {
                yield return null;
                if (Along < -0.7 || !_physics.IsGrounded) continue;
                _physics.ApplyJumpForce(force);
                jumped = true;
            }
            Assert.IsTrue(jumped, "never left the ramp: " + Where);
        }

        private JumpGapDirector MakeDirector()
        {
            var camera = Make("Camera").AddComponent<Camera>();
            camera.gameObject.tag = "MainCamera";
            camera.transform.position = Down(-30).point + Vector3.up * 9f;
            camera.transform.LookAt(Down(-1).point);
            var director = Make("JumpGapDirector").AddComponent<JumpGapDirector>();
            director.SetTerrain(_terrain);
            director.SetPlayer(_rider);
            return director;
        }

        #endregion

        [UnityTest]
        public IEnumerator ItsSolids_StandWhereTheyShould_AndGoWithTheirChunk(
            [Values(JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block)] JumpGapLandingKind kind)
        {
            yield return Build(Find(CourseSection.LightShow, kind));
            JumpGapLanding l = _lip.Landing;
            var meshes = new List<Mesh>();
            Transform walls = null, rail = null, chunk = null;
            foreach (TerrainChunk one in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                foreach (Transform t in one.GetComponentsInChildren<Transform>())
                {
                    if (t.name != TerrainGenerator.JumpGapLandingName && t.name != TerrainGenerator.JumpGapLandingWallsName && !t.name.StartsWith(TerrainGenerator.JumpGapLandingRailName)) continue;
                    if (t.TryGetComponent(out MeshCollider solid))
                    {
                        // Is it this one? Its box is about the middle of the landing
                        _lip.At(0.5 * (l.From + l.TopEnd), 0, out double x, out double z);
                        Vector3 middle = solid.bounds.center;
                        if (new Vector2(middle.x - (float)x, middle.z - (float)z).magnitude > 6f) continue;
                        chunk = one.transform;
                        Assert.AreEqual(ParkFeatureBuilder.GroundLayer, t.gameObject.layer, t.name);
                        Assert.IsTrue(solid.CompareTag("Untagged"), t.name);
                        meshes.Add(solid.sharedMesh);
                        if (t.name == TerrainGenerator.JumpGapLandingWallsName) walls = t;
                    }
                    else if (t.TryGetComponent(out GrindSurface line))
                    {
                        Vector3 from = line.transform.TransformPoint(line.LocalPoints[0]);
                        double along = _lip.Along(from.x, from.z);
                        if (along < l.Near - 2 || along > l.Far || System.Math.Abs(_lip.Across(from.x, from.z)) > 1) continue;
                        rail = t;
                        chunk = one.transform;
                        Assert.Greater(line.PointsCap, 0);
                    }
                }
            }
            Assert.AreEqual(l.Kind == JumpGapLandingKind.House || l.Kind == JumpGapLandingKind.Block, walls != null, "walls");
            if (walls != null) Assert.IsNotNull(walls.GetComponent<SoftWall>(), "nobody is hurt on them");
            Assert.AreEqual(l.Kind == JumpGapLandingKind.Rail || l.Kind == JumpGapLandingKind.Block, rail != null, "a rail");
            if (l.IsSolid)
            {
                RaycastHit top = Down(l.Near + 2);
                Assert.AreEqual(TerrainGenerator.JumpGapLandingName, top.collider.name);
                Assert.IsNotNull(RoofDeck.Of(top.collider));
                _lip.At(l.Near + 2, 0, out double x, out double z);
                Assert.That(top.point.y - _terrain.GroundHeightAt((float)x, (float)z), Is.InRange((float)l.TopAt(l.Near + 2) - 0.35f, (float)l.TopAt(l.Near + 2) + 0.95f));
            }

            Assert.IsNotNull(chunk);
            Private("JumpGaps_ForgetChunk", typeof(TerrainChunk)).Invoke(_terrain, new object[] { chunk.GetComponent<TerrainChunk>() });
            yield return null;
            foreach (Mesh mesh in meshes) Assert.IsTrue(mesh == null, "a mesh was left behind");
        }

        // A tap at an easy pace: on it, along it, and the gap and its extra are paid as one
        [UnityTest]
        public IEnumerator JumpedOnto_ItPaysOnce_AndSaysWhat(
            [Values(JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block)] JumpGapLandingKind kind)
        {
            yield return Build(Find(CourseSection.LightShow, kind));
            MakeRider();
            JumpGapDirector director = MakeDirector();
            yield return null;
            yield return Jump(55f, JumpUp(0f));

            bool on = false;
            for (int i = 0; i < 420; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a wipeout " + Where);
                on |= _physics.IsGrounded && RoofDeck.Of(_physics.GroundCollider) != null || _grind.IsLineGrinding;
            }
            Assert.IsTrue(on, "never on it");
            Assert.AreEqual(1, director.Cleared);

            var gaps = new List<RideNote>();
            foreach (RideNote note in _notes) if (note.Kind == RideNoteKind.GapCleared) gaps.Add(note);
            Assert.AreEqual(1, gaps.Count);
            JumpGap gap = default;
            foreach (JumpGap one in JumpGapLayout.Of(Seed, Settings, _lip.Section, _lip.Cycle, _lip.Lane)) if (System.Math.Abs(one.Z - _lip.Z) < 0.01) gap = one;
            Assert.AreEqual(JumpGapRules.Line(in gap, true), gaps[0].Text);
            Assert.AreEqual(gap.Points + gap.LandingBonus, gaps[0].Points);
        }

        // As high as off a small ramp, by the jump's own sum; charge from 0 to 1
        private float JumpUp(float charge)
        {
            float height = (Constants.Jump.BaseHeight + 1f) * (1f + Constants.Jump.ChargeBonus * charge);
            return Mathf.Sqrt(2f * _physics.Gravity * height);
        }

        // Short of it, on the bank, on the top, at the very end: whatever it is, the ride goes on
        [UnityTest]
        public IEnumerator WhereverItIsMet_FromAbove_TheRideGoesOn(
            [Values(JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block)] JumpGapLandingKind kind,
            [Values(-3f, 1.5f, 6f, 12f)] float past, [Values(45f, 90f)] float kmh)
        {
            yield return Build(Find(CourseSection.LightShow, kind));
            MakeRider();
            yield return null;

            const float drop = 2.5f;
            double at = _lip.Landing.Near + past;
            Vector3 way = new Vector3((float)_lip.DirX, 0f, (float)_lip.DirZ);
            float height = Mathf.Max(Down(at).point.y, Down(System.Math.Max(at - 1, 0)).point.y);
            Vector3 place = Down(at).point;
            place.y = height + drop + (_lip.Landing.Kind == JumpGapLandingKind.Rail ? 1.2f : 0f);
            Put(place - way * (kmh / 3.6f * Mathf.Sqrt(2f * drop / _physics.Gravity)), kmh);
            yield return RideOff(_lip.Landing.Far + 6, 14f);
        }

        // Rides on until so far past the lip, without a fall
        private IEnumerator RideOff(double until, float seconds)
        {
            for (int i = 0; i < seconds / Frame && Along < until; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a wipeout " + Where);
            }
            Assert.GreaterOrEqual(Along, until, "still there: " + Where);
        }

        // Rolled off slowly, a rider lands short of all of them, rides up and over
        [UnityTest]
        public IEnumerator RolledOffTheRamp_ItIsRiddenUp(
            [Values(JumpGapLandingKind.Rail, JumpGapLandingKind.House, JumpGapLandingKind.Deck, JumpGapLandingKind.Block)] JumpGapLandingKind kind,
            [Values(CourseSection.LightShow, CourseSection.Couloir)] CourseSection section)
        {
            yield return Build(Find(section, kind));
            MakeRider();
            yield return null;
            Put(Down(-_lip.Run - 1).point + Vector3.up * 0.1f, 45f);
            yield return RideOff(_lip.Landing.Far + 6, 20f);
        }

        [UnityTest]
        public IEnumerator ItsWall_MetOnTheWayPast_IsNoWipeout([Values(JumpGapLandingKind.House, JumpGapLandingKind.Block)] JumpGapLandingKind kind, [Values(40f, 80f)] float kmh)
        {
            yield return Build(Find(CourseSection.LightShow, kind));
            MakeRider();
            yield return null;
            int side = _lip.Landing.WaySide;
            Put(Down(_lip.Landing.Near - 2, side * (_lip.Landing.Half + 5)).point + Vector3.up * 0.1f, kmh, -side * 45f);
            yield return RideOff(_lip.Landing.Far + 6, 14f);
        }

        // ------------------------------------------------------------------ the couloir on Hard

        // A ramp with something solid past it, far enough up its gully that rocks fall below it
        private static JumpGapLip Upper()
        {
            double start = CourseMap.SectionStart(CourseSection.Couloir, 0);
            for (int lane = 0; lane < 12; lane++)
            {
                foreach (JumpGapLip lip in JumpGapLips.Of(Seed, Settings, CourseSection.Couloir, 0, lane))
                {
                    if (lip.Landing.IsSolid && lip.Z > start + RockfallSim.StartInto && lip.Z < start + 700) return lip;
                }
            }
            Assert.Fail("none");
            return default;
        }

        private CouloirRockfall Rocks()
        {
            var rocks = Make("CouloirRockfall").AddComponent<CouloirRockfall>();
            rocks.SetPlayer(_rider);
            Assert.IsTrue(CouloirRockfall.FallsIn(_manager), "rocks fall in this run");
            return rocks;
        }

        /// <summary>
        /// Down the gully by the line the mountain's own riders take, over a ramp or past it as it comes. The rocks may knock the rider down; what is there to
        /// land on never does, and nobody is held up anywhere.
        /// </summary>
        [UnityTest]
        [Timeout(600000)]
        public IEnumerator ACouloirOnHard_IsRiddenDown_PastLandingsAndRocks()
        {
            const float far = 420f, stuck = 12f;
            yield return Build(Upper(), far + 60f, Difficulty.Hard);
            MakeRider();
            yield return null;
            CouloirRockfall rocks = Rocks();
            Put(Down(-_lip.Run - 10).point + Vector3.up * 0.1f, 45f);

            float start = _rider.transform.position.z, furthest = start, since = 0f;
            int most = 0, falls = 0;
            bool was = false;
            for (int i = 0; i < 100f / Frame && furthest < start + far; i++)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                since += Frame;
                if (at.z > furthest + 4f)
                {
                    furthest = at.z;
                    since = 0f;
                }
                Assert.Less(since, stuck, "held up at " + at + ", " + Where);

                bool near = false;
                if (rocks.Sim != null)
                {
                    most = Mathf.Max(most, rocks.Sim.Boulders.Count);
                    foreach (RockfallBoulder rock in rocks.Sim.Boulders) near |= new Vector2(rock.X - at.x, rock.Z - at.z).magnitude < rock.Radius + 8f;
                }
                bool down = _crash.IsDown;
                if (down && !was)
                {
                    falls++;
                    Assert.IsTrue(near || !JumpGapLips.BlocksLanding(Seed, Settings, at.x, at.z, 1), "a wipeout on a landing, " + at);
                }
                was = down;

                Vector3 going = _physics.Velocity;
                if (down || !NpcZones.TryGetLine(Seed, at.x, at.z, at.z + 14, out double line, out _, Settings))
                {
                    Steer(Key.None);
                    continue;
                }
                float wanted = Mathf.Atan2((float)line - at.x, 14f) * Mathf.Rad2Deg, heading = going.magnitude > 2f ? Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg : _rider.transform.eulerAngles.y;
                float off = Mathf.DeltaAngle(heading, wanted);
                Steer(off > 5f ? Key.D : off < -5f ? Key.A : Key.None);
            }
            Steer(Key.None);
            Assert.GreaterOrEqual(furthest, start + far, "all the way down, after " + falls + " falls");
            Assert.Greater(most, 2, "with rocks about");
        }

        // A landing's wall is a shelter: the rock is in pieces there and does not come out below
        [UnityTest]
        public IEnumerator ARollingRock_BreaksOnALanding()
        {
            yield return Build(Upper(), 120f, Difficulty.Hard);
            MakeRider();
            yield return null;
            CouloirRockfall rocks = Rocks();
            // The rider sets off beside it, out of the rock's way and near enough for it to be there at all
            JumpGapLanding l = _lip.Landing;
            Put(Down(l.Near - 4, l.WaySide * (l.Wide + 3.5)).point + Vector3.up * 0.1f, 0f);
            for (int i = 0; i < 30 && rocks.Sim == null; i++) yield return null;
            Assert.IsNotNull(rocks.Sim);

            // A rock goes the way the gully goes: it sets off as far to one side of that as the landing stands
            _lip.At(l.From - 9, 0, out _, out double z);
            _lip.At(l.From + 3, 0, out double atX, out double atZ);
            double x = CourseMap.GullyCentreX(Seed, _lip.Cycle, _lip.Lane, z) + atX - CourseMap.GullyCentreX(Seed, _lip.Cycle, _lip.Lane, atZ);
            int id = rocks.Sim.Launch((float)x, (float)z, 0f, 9f, 0.9f);
            bool there = true;
            double last = 0;
            for (float until = Time.time + 6f; Time.time < until && there;)
            {
                yield return null;
                there = false;
                foreach (RockfallBoulder rock in rocks.Sim.Boulders)
                {
                    if (rock.Id != id) continue;
                    there = true;
                    last = _lip.Along(rock.X, rock.Z);
                }
            }
            Assert.IsFalse(there, $"still rolling, {last - l.From:0.0} m past where the landing begins");
            Assert.That(last, Is.InRange(l.From - 3, l.TopEnd), "it went to pieces on the landing");
        }
    }
}
