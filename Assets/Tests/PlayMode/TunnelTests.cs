using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Rendering;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// A tunnel made of boxes down a slope as steep as the mountain gets: soft walls, a soft vault, a deck on its back,
    /// and a row of leaning zones that are passages. Falls in it end in it and falls on it end on it, its walls
    /// hurt nobody, and the view stays under its roof. Nothing is pressed. Every frame is 1/60 s of game time.
    /// </summary>
    [TestFixture]
    public class TunnelTests : InputTestFixture
    {
        private const float Frame = 1f / 60f;
        private const int Ground = 8, Player = 9, Obstacles = 10;
        private const float Grade = 0.42f;
        private const float Mouth = 20f, Piece = 32f;       // the tunnel: from here, in zones of this length
        private const int Pieces = 6;
        private const float End = Mouth + Pieces * Piece;
        private const float HalfWidth = 8f, High = 7f, Back = 1.5f;     // Back: from the roof's underside to what is ridden on over it

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;

        private GameObject _managerObject;
        private GameManager _manager;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private CrashHandler _crash;
        private FirstPersonCamera _view;
        private Transform _lens;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);     // or a press can vanish (InputClock)
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = Frame;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;

            _managerObject = new GameObject("GameManager");
            _manager = _managerObject.AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
            // Gone before the Input System is put back, so the rider's actions let go of the devices
            if (_rider != null) Object.DestroyImmediate(_rider);
            for (int i = 0; i < _made.Count; i++)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            if (_managerObject != null) Object.DestroyImmediate(_managerObject);

            CourseOrigin.Reset();
            GameSettings.ThirdPerson = _savedThirdPerson;
            Time.captureDeltaTime = _savedCaptureDeltaTime;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            ControlScheme.SetTouch(false);
            base.TearDown();
        }

        #region Falls

        [UnityTest]
        public IEnumerator AFallInTheTunnel_GetsUpInTheTunnel([Values(0f, 5f, -6.5f)] float x)
        {
            Tunnel(High);
            yield return SetOff(x, 90f, FloorY(90f));
            Assert.AreEqual(UnderKind.SnowTunnel, IndoorZone.Tunnel);
            Assert.IsNull(IndoorZone.Current, "a tunnel is no building: the chase goes on");
            Go(60f, 0f);
            yield return Frames(5);
            Vector3 at = _rider.transform.position;
            Assert.IsTrue(_crash.Knockdown(at - Vector3.forward, 60f));
            yield return Until(() => !_crash.IsDown, 5f);

            Vector3 up = _rider.transform.position;
            Assert.IsFalse(_crash.IsDown);
            Assert.AreEqual(FloorY(up.z), up.y, 0.5f, "on the tunnel's floor, not on its back");
            Assert.Less(Mathf.Abs(up.x), HalfWidth - 0.5f, "between its walls");
            Assert.GreaterOrEqual(up.z, at.z - 0.01f, "never uphill");
            Assert.IsTrue(IndoorZone.InTunnel(up));
        }

        [UnityTest]
        public IEnumerator AFallOnItsBack_GetsUpOnItsBack_AndNotInAHole()
        {
            Tunnel(High, 118f, 130f);
            float top = High + Back;
            yield return SetOff(0f, 100f, FloorY(100f) + top);
            Assert.IsTrue(_physics.GroundIsSigned, "on the deck over the tunnel");
            Assert.AreEqual(UnderKind.None, IndoorZone.Tunnel, "whoever rides on it is not under it");
            Go(60f, 0f);
            yield return Frames(3);
            Assert.IsTrue(_crash.Knockdown(_rider.transform.position - Vector3.forward, 60f));
            while (_crash.IsDown)
            {
                yield return null;
                Assert.IsFalse(IndoorZone.InTunnel(_rider.transform.position), "never through the hole");
                if (_rider.transform.position.z > 130f) break;
            }

            Vector3 up = _rider.transform.position;
            Assert.AreEqual(FloorY(up.z) + top, up.y, 0.5f, "up on top");
            Assert.Less(up.z, 118f, "on this side of the hole");
        }

        #endregion

        #region Walls

        [UnityTest]
        public IEnumerator SquareIntoItsWall_AtSpeed_IsNoWipeout([Values(false, true)] bool jumped)
        {
            Tunnel(High);
            yield return SetOff(0f, 60f, FloorY(60f));
            Go(90f, 70f);
            if (jumped) _physics.ApplyJumpForce(9f);

            float furthest = 0f;
            for (int i = 0; i < 120; i++)
            {
                yield return null;
                Vector3 at = _rider.transform.position;
                furthest = Mathf.Max(furthest, at.x);
                Assert.IsFalse(_crash.IsDown, "nobody is hurt on a soft wall");
                Assert.Less(at.x, HalfWidth, "nor goes through it");
                Assert.Less(at.y, FloorY(at.z) + High, "nor through the roof");
            }
            Assert.Greater(furthest, HalfWidth - 1.5f, "they did meet it");
            Assert.Greater(_physics.CurrentSpeedKmh, 60f, "and kept their speed");
            Assert.Greater(_rider.transform.position.z, 80f, "on down the tunnel");
        }

        [UnityTest]
        public IEnumerator AWallWithALimitOfItsOwn_IsAWipeoutSooner()
        {
            Slab("Floor", 40f, 300f, 0f, 130f, 0f, 0f, true, false);
            Box("Wall", -10f, 10f, -5f, 10f, 20f, 21f, Obstacles, true, true);
            _made[_made.Count - 1].GetComponent<LodgeWall>().CrashKmh = 15f;
            yield return SetOff(0f, 0f, 0f);
            Go(32f, 0f);        // under the ride's own 40
            yield return Until(() => _crash.IsInRagdoll, 4f);
            Assert.IsTrue(_crash.IsInRagdoll);
            Assert.AreEqual(WipeoutCause.Obstacle, _crash.LastCause);
        }

        #endregion

        #region The view and the light

        [UnityTest]
        public IEnumerator TheChaseView_StaysUnderALowRoof_FromPieceToPiece_WithoutAJump()
        {
            Tunnel(3.2f);
            GameSettings.ThirdPerson = true;
            yield return SetOff(0f, -5f, FloorY(-5f));
            Go(60f, 0f);

            float last = float.NaN, until = Time.time + 12f;
            bool sawIt = false;
            while (_rider.transform.position.z < End - 5f && Time.time < until)
            {
                yield return null;
                Assert.IsTrue(_view.ShowsChase);
                Vector3 lens = _lens.position;
                float over = lens.y - FloorY(lens.z);
                if (lens.z > Mouth && lens.z < End)
                {
                    sawIt = true;
                    Assert.Less(over, 3.2f - 0.14f, "under the roof at " + lens.z);
                }
                Assert.Greater(over, 0.3f, "over the floor at " + lens.z);
                if (_rider.transform.position.z > 5f && !float.IsNaN(last)) Assert.Less(Mathf.Abs(over - last), 0.3f, "a jump at " + lens.z);
                last = over;
            }
            Assert.IsTrue(sawIt);
        }

        [UnityTest]
        public IEnumerator TheLight_IsTheTunnels_WhileTheRiderIsInIt()
        {
            Tunnel(High);
            var world = new GameObject("Environment");
            _made.Add(world);
            var sky = world.AddComponent<EnvironmentController>();
            yield return SetOff(0f, -5f, FloorY(-5f));
            yield return Frames(3);
            Assert.AreEqual(0f, sky.TunnelDepth, 1e-3f);
            float day = sky.SnowLightNow.Lit.grayscale;

            // The light eases in real time, whatever the frames are worth: they are kept in the tunnel until it has
            var rider = _rider.GetComponent<PlayerController>();
            rider.RelocateTo(new Vector3(0f, FloorY(90f) + 0.1f, 90f), 0f);
            for (float until = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < until && sky.TunnelDepth < 0.999f;)
            {
                if (_rider.transform.position.z > 150f) rider.RelocateTo(new Vector3(0f, FloorY(90f) + 0.1f, 90f), 0f);
                yield return null;
            }
            Assert.AreEqual(1f, sky.TunnelDepth, 0.01f);
            Assert.Less(sky.SnowLightNow.Lit.grayscale, day, "the snow and its dust are dimmer too");
        }

        #endregion

        #region Many zones

        [UnityTest]
        public IEnumerator OutOfHundredsOfZones_TheRightOneIsFound_UnloadedAndMoved()
        {
            const int count = 400;
            var world = new GameObject("World");
            _made.Add(world);
            var zones = new IndoorZone[count];
            for (int i = 0; i < count; i++) zones[i] = MakeZone(world.transform, new Vector3(0f, FloorY(i * Piece), i * Piece), High);
            yield return null;

            Vector3 At(int i) => zones[i].transform.position + new Vector3(3f, 0.9f - Grade * 5f, 5f);
            for (int i = 0; i < count; i += 7)
            {
                Assert.AreSame(zones[i], IndoorZone.Over(At(i)));
                Assert.IsNull(IndoorZone.At(At(i)), "passages all of them");
                Assert.IsNull(IndoorZone.Over(At(i) + Vector3.up * (High + Back)), "on its back");
            }

            zones[14].gameObject.SetActive(false);
            Assert.IsNull(IndoorZone.Over(At(14)));
            Assert.AreSame(zones[21], IndoorZone.Over(At(21)), "the others are where they were");
            zones[14].gameObject.SetActive(true);
            Assert.AreSame(zones[14], IndoorZone.Over(At(14)));

            void Move(Vector3 delta) => world.transform.position += delta;
            CourseOrigin.Shifted += Move;
            try
            {
                CourseOrigin.Shift(4096.0, -900.0);
                Assert.AreEqual(-4096f, world.transform.position.z, 0.01f);
                for (int i = 0; i < count; i += 7) Assert.AreSame(zones[i], IndoorZone.Over(At(i)));
            }
            finally
            {
                CourseOrigin.Reset();
                CourseOrigin.Shifted -= Move;
            }

            // The roof goes on without a step from one to the next
            for (int i = 1; i < count; i += 50)
            {
                var join = new Vector3(0f, 0f, (i - 0.5f) * Piece);
                Assert.AreEqual(zones[i - 1].RoofAt(join), zones[i].RoofAt(join), 0.02f);
            }
        }

        #endregion

        #region The tunnel and the rider

        private static float FloorY(float z) => -Grade * z;

        /// <summary>The slope, and on it the tunnel, its roof this high over the floor; with a hole through the roof from one z to another.</summary>
        private void Tunnel(float high, float holeFrom = 0f, float holeTo = 0f)
        {
            Slab("Slope", 60f, 320f, 0f, 130f, 0f, Grade, true, false);
            float middle = (Mouth + End) * 0.5f, length = End - Mouth;
            foreach (int side in new[] { -1, 1 })
            {
                // From well under the snow to the roof
                GameObject wall = Slab("Side", 1f, length, side * (HalfWidth + 0.5f), middle, high + 0.5f, Grade, false, true);
                Vector3 scale = wall.transform.localScale;
                wall.transform.position -= wall.transform.up * ((high + 1.5f) * 0.5f);
                wall.transform.localScale = new Vector3(scale.x, high + 1.5f, scale.z);
            }
            if (holeTo > holeFrom)
            {
                Roof(high, Mouth, holeFrom);
                Roof(high, holeTo, End);
            }
            else Roof(high, Mouth, End);

            for (int i = 0; i < Pieces; i++)
            {
                float z = Mouth + (i + 0.5f) * Piece;
                MakeZone(null, new Vector3(0f, FloorY(z), z), high);
            }
        }

        private void Roof(float high, float from, float to)
        {
            Slab("Vault", 2f * HalfWidth + 2f, to - from, 0f, (from + to) * 0.5f, high + 0.3f, Grade, false, true);
            Slab("Back", 2f * HalfWidth + 2f, to - from, 0f, (from + to) * 0.5f, high + Back, Grade, true, false);
        }

        /// <summary>A deck of this length from end to end across the map, its top this far over a floor of a grade through the origin.</summary>
        private GameObject Slab(string name, float width, float length, float x, float z, float over, float grade, bool signed, bool soft)
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.name = name;
            deck.layer = Ground;
            Quaternion turn = Quaternion.Euler(Mathf.Atan(grade) * Mathf.Rad2Deg, 0f, 0f);
            deck.transform.SetPositionAndRotation(new Vector3(x, over - grade * z, z) + turn * new Vector3(0f, -0.1f, 0f), turn);
            deck.transform.localScale = new Vector3(width, 0.2f, length * Mathf.Sqrt(1f + grade * grade));
            if (signed) deck.AddComponent<SignedDeck>();
            if (soft) deck.AddComponent<SoftWall>();
            return deck;
        }

        /// <summary>One piece of the tunnel, its middle on the floor at a place: from a metre under the floor to its roof.</summary>
        private IndoorZone MakeZone(Transform parent, Vector3 floor, float high)
        {
            var go = new GameObject("Zone");
            if (parent != null) go.transform.SetParent(parent, false);
            else _made.Add(go);
            go.transform.localPosition = floor;
            var zone = go.AddComponent<IndoorZone>();
            zone.Kind = IndoorKind.HighRoof;
            zone.Passage = true;
            zone.Under = UnderKind.SnowTunnel;
            zone.Center = new Vector3(0f, (high - 1f) * 0.5f, 0f);
            zone.Size = new Vector3(2f * HalfWidth, high + 1f, Piece + 0.5f);
            zone.CeilingY = high;
            zone.CeilingGrade = Grade;
            return zone;
        }

        private void Box(string name, float x0, float x1, float y0, float y1, float z0, float z1, int layer, bool rock, bool wall)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(box);
            box.name = name;
            box.layer = layer;
            if (rock) box.tag = "Rock";
            box.transform.position = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
            box.transform.localScale = new Vector3(x1 - x0, y1 - y0, z1 - z0);
            if (wall) box.AddComponent<LodgeWall>();
        }

        /// <summary>Built and woken as the scene wakes its rider, with the camera at the eyes; then a run is started and the board settles.</summary>
        private IEnumerator SetOff(float x, float z, float y)
        {
            _rider = new GameObject("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = Player;
            Physics.SyncTransforms();
            _rider.transform.SetPositionAndRotation(new Vector3(x, y + 0.1f, z), Quaternion.identity);

            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.08f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _physics.GroundMask = 1 << Ground;
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _rider.AddComponent<TrickController>();
            _rider.AddComponent<RailGrindController>();
            _rider.AddComponent<PlayerController>();

            var holder = new GameObject("CameraHolder");
            holder.transform.SetParent(_rider.transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("MainCamera");
            eye.transform.SetParent(holder.transform, false);
            eye.AddComponent<Camera>();
            _lens = eye.transform;
            _view = holder.AddComponent<FirstPersonCamera>();

            _rider.SetActive(true);
            _manager.SetPlayerReference(_rider.transform);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            yield return Frames(3);
        }

        /// <summary>Riding at kmh, the nose degrees to the right of straight downhill.</summary>
        private void Go(float kmh, float degrees)
        {
            _rider.transform.rotation = Quaternion.Euler(0f, degrees, 0f);
            _physics.ApplyBoost(kmh / 3.6f - _physics.CurrentSpeed);
        }

        private static IEnumerator Frames(int count)
        {
            for (int i = 0; i < count; i++) yield return null;
        }

        /// <summary>Frames until the condition holds or the seconds of game time have passed.</summary>
        private static IEnumerator Until(System.Func<bool> condition, float seconds)
        {
            float until = Time.time + seconds;
            while (!condition() && Time.time < until) yield return null;
        }

        #endregion
    }
}
