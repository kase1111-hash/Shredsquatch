using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Props;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The trick park on real chunks, with a rider on a simulated keyboard: up and over a wallride, the spine and
    /// the half pipe's lip and down again on the board, off a kicker onto its landing with the next one in
    /// front, along the fence instead of into it, into a stump behind it, over the snow cat and past a barrel in the air
    /// and on the snow. A generator that builds only the chunks it is asked
    /// for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class TrickParkTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private Keyboard _keyboard;
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private GameObject _rider;
        private SnowboardPhysics _physics;
        private JumpController _jump;
        private CrashHandler _crash;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            _keyboard = InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _manager = Make("GameManager").AddComponent<GameManager>();
        }

        [TearDown]
        public override void TearDown()
        {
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

        private GameObject Make(string name)
        {
            var obj = new GameObject(name);
            _made.Add(obj);
            return obj;
        }

        private static float Start => (float)CourseMap.SectionStart(CourseSection.TrickPark, 0);

        private static List<TrickParkItem> All(TrickParkItemKind kind)
        {
            var items = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(Seed, new TerrainFeatureSettings(), -256, Start, 256, Start + CourseMap.TrickParkLength, items);
            items.RemoveAll(i => i.Kind != kind);
            return items;
        }

        private static TrickParkItem First(TrickParkItemKind kind)
        {
            var items = new List<TrickParkItem>();
            TrickParkLayout.ItemsInRect(Seed, new TerrainFeatureSettings(), -256, Start, 256, Start + CourseMap.TrickParkLength, items);
            foreach (TrickParkItem item in items)
            {
                if (item.Kind == kind) return item;
            }
            Assert.Fail("no " + kind);
            return default;
        }

        // The park's chunks of a column over v0 to v1, all of their dressing done
        private IEnumerator Build(float v0, float v1, int column = 0)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("TrickPark_Continue", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo waiting = typeof(TerrainGenerator).GetField("_trickParkWork", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo failed = typeof(TerrainGenerator).GetField("_trickParkFailed", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(carryOn, "TerrainGenerator.TrickPark_Continue");
            Assert.IsNotNull(waiting, "TerrainGenerator._trickParkWork");
            Assert.IsNotNull(failed, "TerrainGenerator._trickParkFailed");

            int first = Mathf.RoundToInt((Start + v0) / ChunkSize), last = Mathf.RoundToInt((Start + v1) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(column, cz) });

            var work = (ICollection)waiting.GetValue(_terrain);
            Assert.Greater(work.Count, 0, "a chunk's own frame only plans");
            for (int i = 0; i < 400 && work.Count > 0; i++)
            {
                carryOn.Invoke(_terrain, null);
                if (i % 8 == 0) yield return null;
            }
            Assert.IsFalse((bool)failed.GetValue(_terrain), "the park's dressing failed");
            Assert.AreEqual(0, work.Count, "and is done in good time");
            Physics.SyncTransforms();
        }

        private static RaycastHit Down(float x, float z)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3(x, 5000f, z), Vector3.down, out RaycastHit hit, 20000f, ~0, QueryTriggerInteraction.Ignore),
                $"nothing at x {x}, v {z - Start}");
            return hit;
        }

        // The snow under a place, whatever is built on it
        private float Snow(float x, float z)
        {
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float height), $"no chunk at x {x}, v {z - Start}");
            return height;
        }

        // A rider on the board at (x, z), nose turned yaw degrees from straight down, at a speed
        private IEnumerator Ride(float x, float z, float yaw, float kmh, bool whole = false)
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            _jump = _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            if (whole) _rider.AddComponent<PlayerController>();
            _rider.transform.SetPositionAndRotation(Down(x, z).point + Vector3.up * 0.1f, Quaternion.Euler(0f, yaw, 0f));
            _rider.SetActive(true);
            yield return null;

            _manager.StartRun(GameMode.Standard);
            controller.enabled = false;
            _rider.transform.SetPositionAndRotation(Down(x, z).point + Vector3.up * 0.1f, Quaternion.Euler(0f, yaw, 0f));
            controller.enabled = true;
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(kmh);
            yield return null;
        }

        // On until the rider is over somewhere, in the air, then until the board is down again; how far over the
        // snow it was when it left, and at the top
        private sealed class Flight
        {
            public bool Flew, Landed;
            public float Left, Peak;
            public Vector3 From, To;
        }

        private IEnumerator Fly(Flight flight, System.Func<Vector3, bool> over, bool pop, float seconds = 6f)
        {
            float until = Time.time + seconds;
            bool tapped = false;
            int air = 0;
            while (Time.time < until)
            {
                if (pop && !tapped && _jump.InTakeoffZone && _jump.TakeoffTimeToLip < TakeoffRules.Window)
                {
                    tapped = true;
                    Press(_keyboard.spaceKey, queueEventOnly: true);
                    yield return null;
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                }
                yield return null;
                Assert.IsFalse(_crash.IsDown, $"a fall at x {_rider.transform.position.x:F1}, v {_rider.transform.position.z - Start:F1}");

                Vector3 feet = _rider.transform.position;
                float height = feet.y - Snow(feet.x, feet.z);
                if (!flight.Flew)
                {
                    // A real flight, not a hop over a ripple
                    air = !_physics.IsGrounded && over(feet) ? air + 1 : 0;
                    if (air == 1)
                    {
                        flight.Left = height;
                        flight.From = feet;
                    }
                    if (air >= 6) flight.Flew = true;
                }
                if (!flight.Flew) continue;
                flight.Peak = Mathf.Max(flight.Peak, height);
                if (!_physics.IsGrounded) continue;
                flight.To = feet;
                flight.Landed = true;
                break;
            }

            // It rides away
            for (int i = 0; flight.Landed && i < 30; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "it fell on the landing");
            }
        }

        [UnityTest]
        public IEnumerator AWallride_IsRiddenUp_AndLandedFrom([Values(false, true)] bool pop)
        {
            TrickParkItem wall = First(TrickParkItemKind.Wallride);
            yield return Build((float)wall.Z - Start - 20f, (float)wall.Z - Start + 90f);

            float x = (float)wall.X, top = x + wall.Side * (float)TrickParkLayout.BankWidth;
            yield return Ride(x - wall.Side * 5f, (float)wall.Z + 1f, wall.Side * 32f, 60f);
            var flight = new Flight();
            yield return Fly(flight, p => (p.x - x) * wall.Side > 2f, pop);

            Assert.IsTrue(flight.Flew, "off its top");
            Assert.Greater(flight.Left, 1.5f, "from up on the bank");
            Assert.That(flight.From.z, Is.InRange((float)wall.Z + 4f, (float)(wall.Z + wall.Length) + 2f));
            Assert.IsTrue(flight.Landed, "and down on the board");
            Assert.Greater((flight.To.x - top) * wall.Side, -1f, "beyond it");
            if (pop) Assert.Greater(flight.Peak, flight.Left + 1.5f, "a jump off its lip goes higher");
        }

        [UnityTest]
        public IEnumerator TheSpine_IsRiddenUpOneSide_AndLandedOnTheOther([Values(-1, 1)] int side)
        {
            TrickParkItem spine = First(TrickParkItemKind.Spine);
            yield return Build((float)spine.Z - Start - 20f, (float)spine.Z - Start + 90f);

            float ridge = (float)spine.X;
            yield return Ride(ridge - side * ((float)TrickParkLayout.BankWidth + 5f), (float)spine.Z + 2f, side * 32f, 60f);
            var flight = new Flight();
            yield return Fly(flight, p => (p.x - ridge) * side > -2.5f, true);

            Assert.IsTrue(flight.Flew, "off its ridge");
            Assert.Greater(flight.Left, 1.5f, "from up on its side");
            Assert.IsTrue(flight.Landed, "and down on the board");
            Assert.Greater((flight.To.x - ridge) * side, 0f, "on the other side");
        }

        [UnityTest]
        public IEnumerator TheHalfPipe_ThrowsARiderOffItsLip_AndCatchesThem([Values(-1, 1)] int side)
        {
            yield return Build(180f, 480f);

            float middle = (float)TrickParkLayout.PipeX, lip = middle + side * (float)TrickParkLayout.PipeLip;
            Assert.Greater(Snow(lip, Start + 300f) - Snow(middle, Start + 300f), 4.5f, "a wall to ride");
            yield return Ride(middle, Start + 262f, side * 45f, 80f);

            // A tap as the board nears the lip, as on the mountain's chutes
            float until = Time.time + 4f;
            while (Time.time < until && (_rider.transform.position.x - lip) * side < -2.5f)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "a fall on the wall");
            }
            Assert.Less(Time.time, until, "the board climbs to the lip");
            Press(_keyboard.spaceKey, queueEventOnly: true);
            yield return null;
            Release(_keyboard.spaceKey, queueEventOnly: true);

            var flight = new Flight();
            yield return Fly(flight, p => true, false);
            Assert.IsTrue(flight.Flew, "into the air");
            Assert.Greater(flight.Peak, 3f, "well over the snow: the lip adds to the jump");
            Assert.IsTrue(flight.Landed, "and down on the board");
        }

        [UnityTest]
        public IEnumerator AKickersLanding_SetsUpTheNextTakeoff([Values(60f, 90f)] float kmh)
        {
            float lip = Start + (float)TrickParkLayout.JumpLip(1, out int size), next = Start + (float)TrickParkLayout.JumpLip(2, out int nextSize);
            yield return Build(lip - Start - 30f, next - Start + 80f);

            yield return Ride(0f, lip - 24f, 0f, kmh);
            var flight = new Flight();
            yield return Fly(flight, p => p.z > lip - 1.5f, true);
            Assert.IsTrue(flight.Flew, "off the lip");
            Assert.AreEqual(lip, flight.From.z, 2f, "at the lip");
            Assert.IsTrue(flight.Landed);
            float knuckle = lip + (float)TrickParkLayout.TableLength(size);
            Assert.Greater(flight.To.z, knuckle - 1f, "over the table");
            Assert.Less(flight.To.z, next - 20f, "with room before the next");

            // And straight on up the next one
            float until = Time.time + 6f;
            bool on = false;
            while (Time.time < until && !on)
            {
                yield return null;
                Vector3 feet = _rider.transform.position;
                on = _physics.IsGrounded && feet.z > next - TrickParkShapes.DeckRun(nextSize) && feet.z < next + 1f && feet.y > Snow(feet.x, feet.z) + 1f;
            }
            Assert.IsTrue(on, "the board is on the next kicker's deck");
            Assert.IsFalse(_crash.IsDown);
        }

        [UnityTest]
        public IEnumerator TheFence_TurnsAStraightRider_DownTheSlope([Values(60f, 110f)] float kmh)
        {
            // Inside the middle column of chunks from v 480 on
            yield return Build(520f, 790f);

            float v = 530f, x = (float)TrickParkLayout.FenceHalf(v) - 4f;
            yield return Ride(x, Start + v, 0f, kmh);
            float until = Time.time + 12f;
            bool touched = false;
            while (Time.time < until && _rider.transform.position.z < Start + 720f)
            {
                yield return null;
                Vector3 feet = _rider.transform.position;
                float room = (float)TrickParkLayout.FenceHalf(feet.z - Start) - feet.x;
                Assert.Greater(room, 0f, $"through the fence at v {feet.z - Start:F0}");
                if (room < 1f) touched = true;
                Assert.IsFalse(_crash.IsDown, $"a fall at v {feet.z - Start:F0}");
            }
            Assert.IsTrue(touched, "it rode into the fence");
            Assert.GreaterOrEqual(_rider.transform.position.z, Start + 720f, "and on down to the lodge");
        }

        [UnityTest]
        public IEnumerator AStump_BehindTheFence_ThrowsWhoeverRidesIntoIt([Values(0, 1)] int snag)
        {
            // One in the right-hand column of chunks with nothing above it on its line
            List<TrickParkItem> stumps = All(TrickParkItemKind.Stump);
            TrickParkItem stump = stumps.Find(s => s.Size == snag && s.X > 200 && s.X < 250 && s.Z > Start + 135 && s.Z < Start + 170
                && !stumps.Exists(o => o.Z < s.Z - 0.1 && o.Z > s.Z - 15.5 && Mathf.Abs((float)(o.X - s.X)) < 1.9f));
            Assert.Greater(stump.Half, 0, "one to ride into");
            yield return Build(100f, 200f, 1);

            float x = (float)stump.X, z = (float)stump.Z;
            Assert.AreEqual((float)stump.Height, Down(x, z).point.y - Snow(x, z), 0.05f, "it stands there");
            yield return Ride(x, z - 14f, 0f, 60f);
            for (int i = 0; i < 120 && !_crash.IsDown; i++) yield return null;
            Assert.IsTrue(_crash.IsDown, "a stump is no jump");
            Assert.Less(_rider.transform.position.z, z + 1f);
        }

        [UnityTest]
        public IEnumerator TheSnowCat_IsRiddenOver()
        {
            TrickParkItem cat = First(TrickParkItemKind.SnowCat);
            float x = (float)cat.X, z = (float)cat.Z, length = (float)cat.Length;
            yield return Build(z - Start - 30f, z - Start + 80f, 1);
            yield return Ride(x, z - 12f, 0f, 60f);
            float highest = 0f;
            for (int i = 0; i < 60 * 5 && _rider.transform.position.z < z + length + 15f; i++)
            {
                yield return null;
                Vector3 feet = _rider.transform.position;
                Assert.IsFalse(_crash.IsDown, $"a fall at {feet.z - z:F1} m along it");
                if (feet.z > z + 5f && feet.z < z + 11f) highest = Mathf.Max(highest, feet.y - Snow(feet.x, feet.z));
            }
            Assert.Greater(_rider.transform.position.z, z + length + 15f, "and away from it");
            Assert.Greater(highest, 1.2f, "over its roof");
        }

        [UnityTest]
        public IEnumerator ABarrel_PaysInTheAir_AndGoesOverOnTheSnow([Values(false, true)] bool hop)
        {
            // The one after the split rail fence stands on plain snow
            TrickParkItem item = All(TrickParkItemKind.Bonk).Find(b => b.X < -50);
            float x = (float)item.X, z = (float)item.Z;
            yield return Build(z - Start - 20f, z - Start + 40f);
            BonkBarrel barrel = null;
            foreach (BonkBarrel b in Object.FindObjectsByType<BonkBarrel>(FindObjectsSortMode.None))
            {
                if (Mathf.Abs(b.transform.position.x - x) < 0.5f && Mathf.Abs(b.transform.position.z - z) < 0.5f) barrel = b;
            }
            Assert.IsNotNull(barrel);

            yield return Ride(x + 0.6f, z - 10f, 0f, 50f, true);
            float before = _manager.CurrentRun.TrickScore;
            bool tapped = false;
            for (int i = 0; i < 120 && !barrel.Tapped && !barrel.Over; i++)
            {
                if (hop && !tapped && _rider.transform.position.z > z - 5.5f)
                {
                    tapped = true;
                    Press(_keyboard.spaceKey, queueEventOnly: true);
                    yield return null;
                    Release(_keyboard.spaceKey, queueEventOnly: true);
                }
                yield return null;
            }
            Assert.AreEqual(hop, barrel.Tapped, "a tap in the air");
            Assert.AreEqual(!hop, barrel.Over, "ridden down on the snow");
            if (hop) Assert.GreaterOrEqual(_manager.CurrentRun.TrickScore, before + BonkBarrel.Points);
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, "nobody falls over a barrel");
            }
        }

        // Knocks the rider down where they ride and waits for them to be up again: wherever the game moves them on the
        // way, it is never far in one go, and never back up the mountain
        private IEnumerator FallAndGetUp()
        {
            CrashHandler crash = _rider.GetComponent<CrashHandler>();
            Assert.IsTrue(crash.Knockdown(_rider.transform.position - Vector3.forward, 60f), "down they go");
            Vector3 last = _rider.transform.position;
            int frames = 0;
            while (crash.IsDown && frames++ < 60 * 15)
            {
                yield return null;
                Vector3 at = _rider.transform.position, moved = at - last;
                Assert.Less(new Vector2(moved.x, moved.z).magnitude, 8f, $"carried off from {last} to {at}");
                Assert.Greater(moved.z, -1f, "back up the mountain");
                Assert.Less(moved.y, 5f, "up in the air");
                last = at;
            }
            Assert.IsFalse(crash.IsDown, "up again");
        }

        [UnityTest]
        public IEnumerator AFallInTheHalfPipe_IsGotUpFromInIt()
        {
            yield return Build(180f, 480f);
            float middle = (float)TrickParkLayout.PipeX;
            yield return Ride(middle, Start + 280f, 0f, 60f, true);
            for (int i = 0; i < 20; i++) yield return null;
            float fell = _rider.transform.position.z;
            yield return FallAndGetUp();
            Vector3 up = _rider.transform.position;
            Assert.That(up.z, Is.InRange(fell - 1f, fell + 60f), "close to where they fell");
            Assert.Less(Mathf.Abs(up.x - middle), (float)TrickParkLayout.PipeLip, "in the pipe");
        }

        // The lodge's own fence takes over where the park's ends: a board sliding down the one goes on past the other
        [UnityTest]
        public IEnumerator ABoardThatSlidesDownTheFence_GoesOnPastItsFoot([Values(-1, 1)] int side, [Values(60f, 110f)] float kmh)
        {
            yield return Build(735f, 860f);
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("Lodge_Continue", hidden);
            var work = (IList)typeof(TerrainGenerator).GetField("_lodgeWork", hidden).GetValue(_terrain);
            for (int i = 0; i < 2000 && work.Count > 0; i++) carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();

            yield return Ride(side * ((float)TrickParkLayout.FenceHalf(740) - 3f), Start + 740f, 0f, kmh);
            float foot = Start + (float)CourseMap.TrickParkLength;
            for (int i = 0; i < 60 * 12 && _rider.transform.position.z < foot + 20f; i++)
            {
                yield return null;
                Assert.IsFalse(_crash.IsDown, $"a fall at x {_rider.transform.position.x:F1}, v {_rider.transform.position.z - Start:F1}");
            }
            Assert.GreaterOrEqual(_rider.transform.position.z, foot + 20f, "on into the forecourt");
        }

        [UnityTest]
        public IEnumerator AChunk_IsDrawn_AndItsMeshesGoWithIt()
        {
            yield return Build(140f, 370f);
            RaycastHit deck = Down(0f, Start + (float)TrickParkLayout.JumpLip(1, out _) - 0.5f);
            Assert.AreEqual(TrickParkBuilder.KickersName, deck.collider.name);
            Mesh solid = ((MeshCollider)deck.collider).sharedMesh;
            TerrainChunk chunk = deck.collider.GetComponentInParent<TerrainChunk>();
            Assert.IsNotNull(chunk);

            int drawn = 0;
            foreach (MeshRenderer renderer in chunk.GetComponentsInChildren<MeshRenderer>(true))
            {
                string root = renderer.transform.parent != null ? renderer.transform.parent.name : "";
                if (root != Shredsquatch.Art.TrickParkArt.SolidsName && root != Shredsquatch.Art.TrickParkArt.FlatName) continue;
                drawn++;
                Assert.IsNotNull(renderer.sharedMaterial, renderer.name);
            }
            // (the three lines' colours and the white are one sheet: ParkPaint)
            Assert.That(drawn, Is.InRange(5, Shredsquatch.Art.TrickParkArt.MaxParts));

            MethodInfo unload = typeof(TerrainGenerator).GetMethod("UnloadChunk", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(unload, "TerrainGenerator.UnloadChunk");
            unload.Invoke(_terrain, new object[] { chunk.ChunkCoord });
            yield return null;
            yield return null;
            Assert.IsTrue(solid == null, "the collider's mesh goes with its chunk");
        }
    }
}
