using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Art;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Tricks;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The first Alpine Lodge on real chunks: its floor, roofs and walls where the plan has them, the right
    /// kind of zone in every room, a coffee sold once a visit to a board on the mat, and a rider let loose at the
    /// front doors who comes out at the far end. A generator that builds only the chunks it is asked for; every
    /// frame is 1/60 s and nothing is pressed.
    /// </summary>
    [TestFixture]
    public class LodgeTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private bool _savedThirdPerson;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private LodgePlan _plan;
        private GameObject _rider;
        private SnowboardPhysics _physics;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
            ControlScheme.SetTouch(false);

            _savedCaptureDeltaTime = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            _savedThirdPerson = GameSettings.ThirdPerson;
            GameSettings.ThirdPerson = false;
            _manager = Make("GameManager").AddComponent<GameManager>();
            _plan = new LodgePlan(Seed, 0, 0);
        }

        [TearDown]
        public override void TearDown()
        {
            for (int i = _made.Count - 1; i >= 0; i--)
            {
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            }
            _made.Clear();
            GameSettings.ThirdPerson = _savedThirdPerson;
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

        // The chunks from v0 to v1 of the lodge, built and dressed
        private IEnumerator Build(double v0, double v1)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            _terrain.Features.SnowBelts = false;    // the arch of the one below the lodge stands where a test rides
            yield return null;

            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", hidden, null, new[] { typeof(Vector2Int) }, null);
            MethodInfo carryOn = typeof(TerrainGenerator).GetMethod("Lodge_Continue", hidden);
            FieldInfo waiting = typeof(TerrainGenerator).GetField("_lodgeWork", hidden);
            Assert.IsNotNull(generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(carryOn, "TerrainGenerator.Lodge_Continue");
            Assert.IsNotNull(waiting, "TerrainGenerator._lodgeWork");

            int cx = Mathf.RoundToInt((float)(_plan.CentreX / ChunkSize));
            int first = Mathf.RoundToInt((float)(_plan.StartZ + v0) / ChunkSize), last = Mathf.RoundToInt((float)(_plan.StartZ + v1) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });

            var work = (IList)waiting.GetValue(_terrain);
            Assert.AreEqual(last - first + 1, work.Count, "every chunk has its share to come");
            int steps = 0;
            while (work.Count > 0 && steps++ < 2000) carryOn.Invoke(_terrain, null);
            Assert.Less(steps, 400, "a chunk is dressed in under two seconds of quiet frames");
            yield return null;
            Physics.SyncTransforms();
        }

        private Vector3 Above(double x, double v, float y) => new Vector3((float)(_plan.CentreX + x), y, (float)(_plan.StartZ + v));

        // The snow's height under (x, v), whatever is over it
        private float Snow(double x, double v)
        {
            RaycastHit[] hits = Physics.RaycastAll(Above(x, v, 5000f), Vector3.down, 20000f, ~0, QueryTriggerInteraction.Ignore);
            foreach (RaycastHit hit in hits) if (hit.collider.GetComponent<TerrainChunk>() != null) return hit.point.y;
            Assert.Fail($"no snow at x {x}, v {v}");
            return 0f;
        }

        private RaycastHit Top(double x, double v)
        {
            Assert.IsTrue(Physics.Raycast(Above(x, v, 5000f), Vector3.down, out RaycastHit hit, 20000f, ~0, QueryTriggerInteraction.Ignore));
            return hit;
        }

        private IndoorKind? KindAt(double x, double v, float up)
        {
            IndoorZone zone = IndoorZone.At(Above(x, v, Snow(x, v) + up));
            return zone != null ? zone.Kind : (IndoorKind?)null;
        }

        [UnityTest]
        public IEnumerator TheBuilding_StandsWhereThePlanHasIt()
        {
            yield return Build(100, 620);

            float zero = Snow(0, 160) - (float)LodgeFloor.Height(160);
            foreach (double v in new[] { 104.0, 126, 190, 250, 300, 312, 400, 520, 600 })
            {
                Assert.AreEqual(zero + (float)LodgeFloor.Height(v), Snow(0, v), 0.06f, "the snow is the plan's floor at v " + v);
            }

            int decks = 0;
            foreach (LodgeSolid s in _plan.Solids)
            {
                if (!s.Ride || (s.Kind != LodgeSolidKind.RoofLine && s.Kind != LodgeSolidKind.RampUp && s.Kind != LodgeSolidKind.RampDown)) continue;
                double x = s.X0 + (s.X1 - s.X0) * 0.3;
                RaycastHit hit = Top(x, s.MidV);
                Assert.AreEqual(zero + (float)s.TopAt(s.MidV), hit.point.y, 0.08f, $"{s.Kind} at v {s.V0}");
                Assert.IsNotNull(hit.collider.GetComponentInParent<SignedDeck>());
                Assert.AreEqual(LayerMask.NameToLayer("Ground"), hit.collider.gameObject.layer);
                Assert.IsTrue(hit.collider.CompareTag("Untagged"), "riding on it is not a crash");
                Assert.Greater(hit.normal.y, 0.82f, "somewhere to stand after a fall");
                Assert.IsTrue(IndoorFloor.IsClear(hit.point, null, new Collider[16]) || s.Kind != LodgeSolidKind.RoofLine, $"with room to stand, at v {s.MidV}");
                decks++;
            }
            Assert.Greater(decks, 15);

            foreach (LodgeSolid s in _plan.Solids)
            {
                if (s.Kind != LodgeSolidKind.Cabins && s.Kind != LodgeSolidKind.CourtRooms) continue;
                RaycastHit hit = Top(s.MidX, s.MidV);
                Assert.IsNotNull(hit.collider.GetComponentInParent<LodgeWall>(), s.Kind.ToString());
                Assert.IsTrue(hit.collider.CompareTag("Rock"));
            }
        }

        [UnityTest]
        public IEnumerator EveryRoom_HasItsKindOfZone_AndTheRoofsAreOpenAir()
        {
            yield return Build(100, 620);
            int m = _plan.Side;

            Assert.AreEqual(IndoorKind.HighRoof, KindAt(0, 130, 1f), "the lobby");
            Assert.AreEqual(IndoorKind.OpenAir, KindAt(0, 220, 1f), "the shop hall");
            Assert.AreEqual(IndoorKind.LowRoof, KindAt(m * 18, 230, 1f), "a shop to ride through");
            Assert.AreEqual(IndoorKind.LowRoof, KindAt(m * 18, 206, 1f), "and just before its door");
            Assert.AreEqual(IndoorKind.OpenAir, KindAt(m * 18, 230, 7f), "the roof over it");
            Assert.AreEqual(IndoorKind.OpenAir, KindAt(m * 18, 420, 5.7f), "a roof line");
            Assert.AreEqual(IndoorKind.OpenAir, KindAt(0, 550, 1f), "the coffee court");
            Assert.AreEqual(IndoorKind.LowRoof, KindAt(m * 7, 578, 1f), "under the coffee bar's roof");
            Assert.IsNull(KindAt(0, 660, 1f), "out on the mountain again");
        }

        [UnityTest]
        public IEnumerator AChunk_IsOneModel_WithinItsDraws_AndGoesWhole()
        {
            yield return Build(300, 300);
            TerrainChunk chunk = Object.FindAnyObjectByType<TerrainChunk>();
            Transform model = chunk.transform.Find(LodgeHallArt.ModelName);
            Assert.IsNotNull(model);
            Assert.That(model.GetComponentsInChildren<MeshRenderer>(true).Length, Is.InRange(10, LodgeHallArt.MaxParts));
            Assert.IsEmpty(model.GetComponentsInChildren<Light>(true));
            Mesh mesh = model.GetComponentInChildren<MeshFilter>(true).sharedMesh;

            int colliders = 0;
            foreach (Collider c in chunk.GetComponentsInChildren<Collider>(true)) if (c.enabled && !c.isTrigger) colliders++;
            Assert.LessOrEqual(colliders, 300, "the lodge's 250, and what else the chunk has");

            Vector3 hall = Above(0, 300, Snow(0, 300) + 1f);
            Assert.IsNotNull(IndoorZone.At(hall));

            Object.Destroy(chunk.gameObject);
            yield return null;
            yield return null;
            Assert.IsTrue(mesh == null, "its meshes go with it");
            Assert.IsNull(IndoorZone.At(hall), "and its zones");
        }

        private IEnumerator Ride(double x, double v, float kmh, bool whole = false)
        {
            _rider = Make("Player");
            _rider.SetActive(false);
            _rider.tag = "Player";
            _rider.layer = LayerMask.NameToLayer("Player");
            _rider.transform.position = Above(x, v, Snow(x, v) + 0.1f);
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.3f;
            _rider.AddComponent<PlayerInput>();
            _physics = _rider.AddComponent<SnowboardPhysics>();
            if (whole)
            {
                _rider.AddComponent<JumpController>();
                _rider.AddComponent<CrashHandler>();
                _rider.AddComponent<PlayerController>();
            }
            _rider.SetActive(true);
            yield return null;

            _manager.StartRun(GameMode.Standard);
            Put(x, v, kmh);
        }

        private void Put(double x, double v, float kmh)
        {
            var controller = _rider.GetComponent<CharacterController>();
            controller.enabled = false;
            _rider.transform.SetPositionAndRotation(Above(x, v, Snow(x, v) + 0.1f), Quaternion.identity);
            controller.enabled = true;
            Physics.SyncTransforms();
            _physics.SetSpeedAfterRecovery(kmh);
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

        private double V => _rider.transform.position.z - _plan.StartZ;

        [UnityTest]
        public IEnumerator RidingOverTheMat_AsksForOneCoffee()
        {
            yield return Build(500, 620);
            int asked = 0;
            _manager.OnCoffeeSale += _ => asked++;

            yield return Ride(_plan.Side * 7, 552, 30f);
            for (int i = 0; i < 600 && V < 597; i++) yield return null;
            Assert.GreaterOrEqual(V, 597.0, "it rode on past the bar");
            Assert.AreEqual(1, asked, "once a visit");
            Assert.AreEqual(GameState.Playing, _manager.CurrentState, "an empty pocket stops nobody");
        }

        [UnityTest]
        public IEnumerator RidingOverTheBikeShopsMat_IsAskedOnceAVisit_AndNeverForACoffee()
        {
            yield return Build(500, 620);
            _manager.Progress.SnowBikeUnlocked = false;
            var asked = new List<BikeSale>();
            int coffees = 0;
            _manager.OnBikeShop += asked.Add;
            _manager.OnCoffeeSale += _ => coffees++;

            yield return Ride(_plan.Side * -8, 552, 30f);
            for (int pass = 0; pass < 2; pass++)
            {
                Put(_plan.Side * -8, 552, 30f);
                for (int i = 0; i < 600 && V < 591; i++)
                {
                    yield return null;
                    if (_manager.CurrentState == GameState.Paused) _manager.ResumeGame();     // it could be bought
                }
                Assert.GreaterOrEqual(V, 591.0, "it rode on past the shop");
                Assert.AreEqual(1, asked.Count, "once a visit");
            }
            Assert.AreEqual(0, coffees);
        }

        [UnityTest]
        public IEnumerator ComingBackToTheMat_BuysNoSecondCoffee_UntilTheNextRun()
        {
            yield return Build(500, 620);
            int sold = 0;
            _manager.OnCoffeeSale += sale => sold += sale == CoffeeSale.Sold ? 1 : 0;

            yield return Ride(_plan.Side * 7, 552, 30f);
            for (int run = 1; run <= 2; run++)
            {
                _manager.CurrentRun.CoinsCollected = 350;
                for (int pass = 0; pass < 3; pass++)
                {
                    Put(_plan.Side * 7, 552, 30f);
                    for (int i = 0; i < 600 && V < 597; i++)
                    {
                        yield return null;
                        if (_manager.CurrentState == GameState.Paused) _manager.ResumeGame();     // the receipt
                    }
                    Assert.GreaterOrEqual(V, 597.0, "it rode on past the bar");
                    Assert.AreEqual(run, sold, $"run {run}, pass {pass + 1}");
                }
                Assert.AreEqual(250, _manager.CurrentRun.CoinsHeld);
                _manager.StartRun(GameMode.Standard);
            }
        }

        [UnityTest]
        public IEnumerator AFallAtTheFrontOrOnTheTerrace_IsGotUpFromThere([Values(40, 660)] int v)
        {
            yield return Build(v - 60, v + 100);
            yield return Ride(2, v, 40f, true);
            for (int i = 0; i < 20; i++) yield return null;
            double fell = V;
            yield return FallAndGetUp();
            Assert.That(V, Is.InRange(fell - 1, fell + 45), "close to where they fell");
        }

        // Off the end of a wing at speed and straight on: the coffee yard's wall turns the board down to the court
        [UnityTest]
        public IEnumerator StraightOffAWing_TheYardsWallTurnsTheBoard([Values(-46, 46)] int x)
        {
            yield return Build(400, 560);
            yield return Ride(x, 416, 100f, true);
            CrashHandler crash = _rider.GetComponent<CrashHandler>();
            for (int i = 0; i < 60 * 20 && V < LodgePlan.CourtV + 4; i++)
            {
                yield return null;
                Assert.IsFalse(crash.IsDown, $"a fall at x {_rider.transform.position.x - _plan.CentreX:F1}, v {V:F1}");
            }
            Assert.GreaterOrEqual(V, LodgePlan.CourtV + 4, "down into the coffee court");
            Assert.Less(Mathf.Abs(_rider.transform.position.x - (float)_plan.CentreX), (float)LodgePlan.CourtHalf);
        }

        [UnityTest]
        public IEnumerator RidingPastTheMat_AsksForNone()
        {
            yield return Build(500, 620);
            int asked = 0;
            _manager.OnCoffeeSale += _ => asked++;

            yield return Ride(-_plan.Side * 4, 552, 30f);
            for (int i = 0; i < 600 && V < 597; i++) yield return null;
            Assert.GreaterOrEqual(V, 597.0);
            Assert.AreEqual(0, asked);
        }

        // Down the middle way beside the handrail, where nothing stands: over every bank and every seam of the floor
        [UnityTest]
        public IEnumerator LetGoAtTheTop_ABoardComesOutAtTheEnd([Values(-3, 3)] int x)
        {
            yield return Build(0, 720);
            yield return Ride(x, 70, 40f);
            double last = V;
            int stuck = 0;
            for (int i = 0; i < 60 * 120 && V < 640; i++)
            {
                yield return null;
                if (i % 60 != 59) continue;
                stuck = V - last < 0.5 ? stuck + 1 : 0;
                Assert.Less(stuck, 8, $"stuck at x {_rider.transform.position.x - _plan.CentreX:F1}, v {V:F1}");
                last = V;
            }
            Assert.GreaterOrEqual(V, 640.0, "through the whole lodge with nobody steering");
        }
    }
}
