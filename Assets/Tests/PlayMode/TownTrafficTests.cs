using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Modes;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Town;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The town's traffic in a run: a car driving at a rider standing in its lane knocks them
    /// down (in every mode), one passing close pays a close call, the vehicles go when the rider
    /// leaves the town, their bodies are drawn only from the street, and a rider coming down on one is
    /// thrown back up off its roof and is not hit. Each vehicle is put on its street with
    /// TrafficSim.Launch, on a patch of flat snow in the first town's street 0.
    /// </summary>
    [TestFixture]
    public class TownTrafficTests
    {
        private const int Seed = 42;

        private HashSet<GameObject> _before;
        private readonly List<TrafficNews> _news = new List<TrafficNews>();
        private GameManager _gameManager;
        private TownTraffic _traffic;
        private GameObject _rider;
        private CrashHandler _crash;
        private PlayerController _player;
        private float _streetZ;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _before = new HashSet<GameObject>(Roots());
            _news.Clear();
            TrafficEvents.OnNews += Listen;

            // No player on the terrain: it builds no chunk, and the traffic seats its bodies on the rider's height
            TerrainGenerator terrain = new GameObject("TerrainGenerator").AddComponent<TerrainGenerator>();
            terrain.SetSeed(Seed);
            _gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            _traffic = new GameObject("GameModes").AddComponent<TownTraffic>();
            yield return null;

            // Flat snow 400 m into the first town
            _streetZ = (float)(TownLayout.TownStart(0) + 400);
            GameObject snow = GameObject.CreatePrimitive(PrimitiveType.Plane);
            snow.name = "FlatSnow";
            snow.layer = LayerMask.NameToLayer("Ground");
            snow.transform.position = new Vector3((float)TownLayout.StreetCentreX(Seed, 0, 0), 0f, _streetZ);
            snow.transform.localScale = new Vector3(40f, 1f, 40f);

            _rider = new GameObject("Player");
            _rider.tag = "Player";
            var controller = _rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            _rider.AddComponent<PlayerInput>();
            _rider.AddComponent<SnowboardPhysics>();
            _rider.AddComponent<JumpController>();
            _crash = _rider.AddComponent<CrashHandler>();
            _player = _rider.AddComponent<PlayerController>();
            yield return null;

            _gameManager.SetPlayerReference(_rider.transform);
            _traffic.SetPlayer(_rider);
            _traffic.SetTerrain(terrain);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TrafficEvents.OnNews -= Listen;
            Time.timeScale = 1f;
            foreach (GameObject root in Roots())
            {
                if (root != null && !_before.Contains(root) && !root.name.StartsWith("[")) Object.Destroy(root);
            }
            yield return null;
        }

        private void Listen(TrafficNews news) => _news.Add(news);

        private static List<GameObject> Roots()
        {
            var roots = new List<GameObject>();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.parent == null) roots.Add(t.gameObject);
            }
            return roots;
        }

        private bool Heard(TrafficMoment moment)
        {
            foreach (TrafficNews news in _news)
            {
                if (news.Moment == moment) return true;
            }
            return false;
        }

        // A run in mode with the rider standing at x across street 0's centre line, in the town
        private IEnumerator StandInTown(GameMode mode, float x)
        {
            _gameManager.StartRun(mode);
            yield return null;
            _player.TeleportTo(new Vector3(x, 0.05f, _streetZ), Quaternion.identity);
            yield return null;
            yield return null;
            Assert.IsNotNull(_traffic.Sim, "the traffic found the terrain");
            Assert.IsTrue(TownTraffic.RiderInTown, "the rider is in the town");
            Assert.IsTrue(Heard(TrafficMoment.TownEntered));
        }

        // The uphill lane's centre (lane -1): its cars drive up the street, at a rider standing in it
        private static float UphillLane => (float)TownLayout.LaneCentreX(Seed, 0, 0, -1);

        [UnityTest]
        public IEnumerator HeadOnCar_KnocksTheRiderDown()
        {
            yield return StandInTown(GameMode.Standard, UphillLane);
            Vector3 at = _rider.transform.position;
            _traffic.Sim.Launch(0, 0, -1, VehicleKind.Car, at.z + 30f, 10f);

            bool down = false;
            for (float waited = 0f; waited < 6f && !down; waited += Time.deltaTime)
            {
                yield return null;
                down = _crash.IsInRagdoll || _crash.IsRecovering;
            }
            Assert.IsTrue(down, "a car driving at the rider knocks them down");
            Assert.IsTrue(Heard(TrafficMoment.Knockdown));
            Assert.IsTrue(Heard(TrafficMoment.Horn), "it sounded its horn first");
        }

        [UnityTest]
        public IEnumerator Traffic_RunsInAvalancheAndStorm()
        {
            foreach (GameMode mode in new[] { GameMode.Avalanche, GameMode.Storm })
            {
                _news.Clear();
                yield return StandInTown(mode, UphillLane);
                Vector3 at = _rider.transform.position;
                _traffic.Sim.Launch(0, 0, -1, VehicleKind.Plow, at.z + 30f, 6f);

                bool down = false;
                for (float waited = 0f; waited < 8f && !down; waited += Time.deltaTime)
                {
                    yield return null;
                    down = _crash.IsInRagdoll || _crash.IsRecovering;
                }
                Assert.IsTrue(down, $"a plow knocks the rider down in {mode}");
                for (float waited = 0f; waited < 6f && !_crash.Vulnerable; waited += Time.deltaTime) yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PassingClose_PaysCloseCall()
        {
            // A metre clear of a car's side
            float x = UphillLane + TrafficSim.CarHalfWidth + TrafficSim.RiderRadius + 1f;
            yield return StandInTown(GameMode.Standard, x);
            Vector3 at = _rider.transform.position;
            _traffic.Sim.Launch(0, 0, -1, VehicleKind.Car, at.z + 30f, 10f);

            for (float waited = 0f; waited < 6f && !Heard(TrafficMoment.CloseCall); waited += Time.deltaTime) yield return null;
            Assert.IsTrue(Heard(TrafficMoment.CloseCall), "a car passing a metre off is a close call");
            foreach (TrafficNews news in _news)
            {
                if (news.Moment == TrafficMoment.CloseCall) Assert.AreEqual(TownTraffic.CloseCallPoints, news.Points);
            }
            Assert.IsFalse(_crash.IsInRagdoll, "and no hit");
        }

        [UnityTest]
        public IEnumerator LeavingTheTown_ClearsTheVehicles()
        {
            yield return StandInTown(GameMode.Standard, UphillLane + 8f);
            Vector3 at = _rider.transform.position;
            _traffic.Sim.Launch(0, 0, 1, VehicleKind.Car, at.z + 60f, 10f);
            yield return null;
            Assert.Greater(_traffic.Sim.Vehicles.Count, 0);
            Assert.Less(_traffic.NearestVehicleDistance, 100f);

            // Back up the mountain, above the town
            _player.TeleportTo(new Vector3(at.x, 0.05f, (float)TownLayout.TownStart(0) - 300f), Quaternion.identity);
            yield return null;
            yield return null;

            Assert.IsFalse(TownTraffic.RiderInTown);
            Assert.IsTrue(Heard(TrafficMoment.TownLeft));
            Assert.AreEqual(0, _traffic.Sim.Vehicles.Count, "the vehicles go with the town");
            Assert.IsTrue(float.IsPositiveInfinity(_traffic.NearestVehicleDistance));
            foreach (Transform body in _traffic.transform) Assert.IsFalse(body.gameObject.activeSelf, body.name + " is put away");
        }

        [UnityTest]
        public IEnumerator Bodies_AreNotColliders()
        {
            yield return StandInTown(GameMode.Standard, UphillLane + 8f);
            Vector3 at = _rider.transform.position;
            _traffic.Sim.Launch(0, 0, 1, VehicleKind.Car, at.z + 40f, 10f);
            _traffic.Sim.Launch(0, 0, 1, VehicleKind.Van, at.z + 60f, 10f);
            _traffic.Sim.Launch(0, 0, 1, VehicleKind.Plow, at.z + 80f, 6f);
            yield return null;
            yield return null;

            Assert.GreaterOrEqual(_traffic.transform.childCount, 3, "a body for each vehicle");
            foreach (Collider c in _traffic.GetComponentsInChildren<Collider>(true))
            {
                Assert.AreEqual(TownTraffic.DeckName, c.name, "nothing but a roof is ever solid");
                Assert.IsFalse(c.enabled, "and not for a rider on the street");
            }
            foreach (Transform body in _traffic.transform)
            {
                Assert.AreEqual(1, body.GetComponentsInChildren<Renderer>(true).Length, body.name + " is one draw");
                Assert.AreEqual(1, body.GetComponent<MeshRenderer>().sharedMaterials.Length);
                Assert.Greater(body.GetComponent<MeshFilter>().sharedMesh.triangles.Length, 300);
            }
        }

        [UnityTest]
        public IEnumerator OnTheRoadAcross_CarsDriveSideways_ByTheRunsClock()
        {
            // Above the crossing 318 m into the town, clear of the lanes, the cross road just turned green there
            yield return StandInTown(GameMode.Standard, UphillLane + 8f);
            _player.TeleportTo(new Vector3(UphillLane + 12f, 0.05f, (float)(TownLayout.TownStart(0) + TownLayout.CrossingV(1) - 12)), Quaternion.identity);
            _gameManager.CurrentRun.RunSeconds = 20 * 7 + 12;
            yield return null;
            yield return null;

            int across = 0;
            foreach (TownVehicle v in _traffic.Sim.Vehicles) across += v.Axis;
            Assert.Greater(across, 0, "something crosses");

            int sideways = 0;
            foreach (Transform body in _traffic.transform)
            {
                if (!body.gameObject.activeSelf) continue;
                float turned = Mathf.Abs(Vector3.Dot(body.forward, Vector3.right));
                if (turned > 0.95f) sideways++;
                else Assert.Less(turned, 0.05f, body.name + " is on a street or on a road across it");
            }
            Assert.AreEqual(across, sideways, "each points the way it goes");

            // The clock stands still, and so do they
            _gameManager.PauseGame();
            yield return null;
            var at = new Dictionary<Transform, Vector3>();
            foreach (Transform body in _traffic.transform) at[body] = body.position;
            for (int i = 0; i < 10; i++) yield return null;
            foreach (KeyValuePair<Transform, Vector3> pair in at) Assert.AreEqual(pair.Value, pair.Key.position, pair.Key.name + " moved while the game was paused");
            _gameManager.ResumeGame();
        }

        [UnityTest]
        public IEnumerator ComingDownOnATrafficRoof_BouncesAndSlidesOff(
            [Values(VehicleKind.Car, VehicleKind.Van, VehicleKind.Plow)] VehicleKind kind, [Values(60f, 80f, 110f)] float kmh)
        {
            float saved = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / 60f;
            try
            {
                float lane = (float)TownLayout.LaneCentreX(Seed, 0, 0, 1);
                yield return StandInTown(GameMode.Standard, lane + 8f);
                var physics = _rider.GetComponent<SnowboardPhysics>();
                Collider landedOn = null;
                _rider.GetComponent<JumpController>().OnLand += (air, clean) =>
                {
                    if (landedOn == null && RoofDeck.Of(physics.GroundCollider) != null) landedOn = physics.GroundCollider;
                };

                // Three metres over its roof, behind it by what the rider gains on it on the way down
                const float drop = 3f, driving = 8f;
                _traffic.Sim.Launch(0, 0, 1, kind, _streetZ, driving);
                yield return null;      // its body is seated on the street while the rider still stands there
                float roof = kind == VehicleKind.Plow ? TrafficSim.PlowRoof : kind == VehicleKind.Van ? TrafficSim.VanRoof : TrafficSim.CarRoof;
                float seconds = Mathf.Sqrt(2f * drop / physics.Gravity);
                _player.TeleportTo(new Vector3(lane, roof + drop, _streetZ + driving * Time.deltaTime - (kmh / 3.6f - driving) * seconds), Quaternion.identity);
                physics.SetSpeedAfterRecovery(kmh);
                RoofRideTests.Fly(physics, kmh);

                float most = 0f;
                bool off = false;
                for (int i = 0; i < 600 && !off; i++)
                {
                    yield return null;
                    Assert.IsFalse(_crash.IsDown, "no wipeout, at " + _rider.transform.position);
                    if (landedOn == null) continue;
                    most = Mathf.Max(most, physics.Velocity.y);
                    off = physics.IsGrounded && RoofDeck.Of(physics.GroundCollider) == null;
                }
                Assert.IsNotNull(landedOn, "the roof was missed");
                Assert.AreEqual(TownTraffic.DeckName, landedOn.name);
                Assert.GreaterOrEqual(most, BounceRules.Least - 0.5f, "thrown back up");
                Assert.IsTrue(off, "and off onto the street");
                Assert.IsFalse(Heard(TrafficMoment.Knockdown));
            }
            finally
            {
                Time.captureDeltaTime = saved;
            }
        }
    }
}
