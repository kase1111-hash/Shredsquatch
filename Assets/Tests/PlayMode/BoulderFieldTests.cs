using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The boulder field on real chunks: solid boulders where the layout puts them, ice ramps that are ridden like the
    /// ground and are ice underfoot, a ramp that throws a rolling rider over its rocks onto the
    /// next creek's clear landing, and a creek that can be ridden without touching a stone. A bare rider
    /// (no jump controller) and a generator that builds only the chunks it is asked for; every
    /// frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class BoulderFieldTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;
        private const int IdleFrames = 160;

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private MethodInfo _generate, _carryOn;

        [SetUp]
        public override void Setup()
        {
            base.Setup();
            InputClock.PastPlayModeEntry(this);
            InputSystem.AddDevice<Keyboard>();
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

        private static List<BoulderRamp> RampsIn(double minX, double minZ, double maxX, double maxZ)
        {
            var ramps = new List<BoulderRamp>();
            BoulderFieldLayout.RampsInRect(Seed, new TerrainFeatureSettings(), minX, minZ, maxX, maxZ, ramps);
            return ramps;
        }

        /// <summary>The first ramp whose ride, from well up its creek to its landing, lies in one column of chunks.</summary>
        private static BoulderRamp OneRamp()
        {
            double start = CourseMap.SectionStart(CourseSection.Boulders, 0);
            foreach (BoulderRamp ramp in RampsIn(-600, start + 150, 600, start + 700))
            {
                double column = System.Math.Round(ramp.LipX / ChunkSize) * ChunkSize;
                if (System.Math.Abs(ramp.LipX - column) < 90) return ramp;
            }
            Assert.Fail("no ramp to test on");
            return default;
        }

        // The generator with a column of chunks built and their boulder field finished
        private IEnumerator Build(int cx, int firstZ, int lastZ)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            _terrain.SetSeed(Seed);
            yield return null;

            _generate = typeof(TerrainGenerator).GetMethod("GenerateChunk", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(Vector2Int) }, null);
            _carryOn = typeof(TerrainGenerator).GetMethod("Sections_Continue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(_generate, "TerrainGenerator.GenerateChunk");
            Assert.IsNotNull(_carryOn, "TerrainGenerator.Sections_Continue");

            for (int cz = firstZ; cz <= lastZ; cz++) _generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            for (int i = 0; i < IdleFrames; i++) _carryOn.Invoke(_terrain, null);
            yield return null;
            Physics.SyncTransforms();
        }

        // The row of chunks in the middle of the first boulder field
        private static int Middle => Mathf.RoundToInt((float)(CourseMap.SectionStart(CourseSection.Boulders, 0) + 0.5 * CourseMap.BouldersLength) / ChunkSize);

        private static TerrainChunk ChunkAt(int cx, int cz)
        {
            foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None))
            {
                if (chunk.ChunkCoord == new Vector2Int(cx, cz)) return chunk;
            }
            Assert.Fail($"no chunk ({cx}, {cz})");
            return null;
        }

        private static RaycastHit Down(double x, double z)
        {
            Assert.IsTrue(Physics.Raycast(new Vector3((float)x, 5000f, (float)z), Vector3.down, out RaycastHit hit, 20000f, ~0,
                QueryTriggerInteraction.Ignore), $"nothing under ({x}, {z})");
            return hit;
        }

        [UnityTest]
        public IEnumerator AChunk_GetsItsBouldersRampsAndIce_AndLetsThemGo()
        {
            int cz = Middle;
            yield return Build(0, cz, cz);
            TerrainChunk chunk = ChunkAt(0, cz);
            double minZ = cz * ChunkSize - 128.0;

            // One ball to a solid boulder, its top where the boulder's is
            var rocks = new List<BoulderRock>();
            BoulderFieldLayout.RocksInRect(Seed, new TerrainFeatureSettings(), -128, minZ, 128, minZ + 256, rocks);
            CragLayout.ClearRocks(Seed, new TerrainFeatureSettings(), rocks);
            Transform holder = chunk.transform.Find("BoulderSolids");
            Assert.IsNotNull(holder, "no solid boulders");
            Assert.IsTrue(holder.CompareTag("Rock"), "hitting one is a crash");
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), holder.gameObject.layer);
            int solid = 0;
            foreach (BoulderRock rock in rocks)
            {
                if (!rock.Solid) continue;
                solid++;
                if (solid % 9 != 0) continue;
                RaycastHit top = Down(rock.X, rock.Z);
                Assert.IsTrue(top.collider.CompareTag("Rock"), $"nothing solid at ({rock.X:F1}, {rock.Z:F1})");
                float snow = chunk.transform.position.y + chunk.SampleSurfaceHeight((float)rock.X, (float)(rock.Z - cz * ChunkSize));
                Assert.AreEqual(rock.Height, top.point.y - snow, 0.05f);
            }
            Assert.Greater(solid, 100);
            Assert.AreEqual(solid, holder.GetComponents<SphereCollider>().Length);

            // The ramps: ground to ride, marked as ice, each with a takeoff that never jumps by itself
            List<BoulderRamp> ramps = RampsIn(-128, minZ, 128, minZ + 256);
            IceDeck[] decks = chunk.GetComponentsInChildren<IceDeck>();
            Assert.Greater(ramps.Count, 0);
            Assert.AreEqual(ramps.Count, decks.Length);
            var meshes = new List<Mesh>();
            foreach (IceDeck deck in decks)
            {
                Assert.AreEqual("Untagged", deck.tag, "riding on it is not a crash");
                Assert.AreEqual(LayerMask.NameToLayer("Ground"), deck.gameObject.layer);
                meshes.Add(deck.GetComponent<MeshCollider>().sharedMesh);
                RampZone zone = deck.GetComponentInChildren<RampZone>();
                Assert.IsNotNull(zone);
                Assert.IsTrue(zone.Takeoff);
                Assert.IsFalse(zone.AutoLaunch);
            }
            foreach (BoulderRamp ramp in ramps)
            {
                RaycastHit lip = Down(ramp.LipX - ramp.DirX * 0.2, ramp.LipZ - ramp.DirZ * 0.2);
                Assert.IsNotNull(lip.collider.GetComponent<IceDeck>(), "the deck is under the board at the lip");
                Assert.Greater(lip.normal.y, 0.87f, "no steeper than 30 degrees");
                RaycastHit past = Down(ramp.LipX + ramp.DirX * 0.8, ramp.LipZ + ramp.DirZ * 0.8);
                Assert.That(lip.point.y - past.point.y, Is.InRange(1.8f, 3.2f), "and drops away past it");
            }

            // Drawn: boulders, and the ramps with the creeks' edges, in few pieces
            Assert.IsNotNull(chunk.transform.Find("BoulderIce"));
            Assert.IsNotNull(chunk.transform.Find("BouldersLow"));
            int draws = 0;
            foreach (string name in new[] { "Boulders", "BouldersLow", "BoulderIce" })
            {
                Transform drawn = chunk.transform.Find(name);
                if (drawn != null) draws += drawn.GetComponentsInChildren<MeshRenderer>(true).Length;
            }
            Assert.That(draws, Is.InRange(5, 16));

            // Gone with its chunk, meshes and all
            typeof(TerrainGenerator).GetMethod("UnloadChunk", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_terrain, new object[] { new Vector2Int(0, cz) });
            yield return null;
            yield return null;
            foreach (Mesh mesh in meshes) Assert.IsTrue(mesh == null, "a ramp's collider mesh outlived its chunk");
        }

        private SnowboardPhysics Rider(Vector3 feet, Vector3 heading, float kmh, out CharacterController controller)
        {
            GameObject rider = Make("Rider");
            rider.SetActive(false);
            controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.5f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.transform.SetPositionAndRotation(feet + Vector3.up * 0.1f, Quaternion.LookRotation(heading));
            rider.SetActive(true);
            physics.SetTerrain(_terrain);
            return physics;
        }

        [UnityTest]
        public IEnumerator ARamp_IsIceUnderfoot_AndThrowsTheRiderOverTheRocks([Values(65f, 95f)] float kmh)
        {
            BoulderRamp ramp = OneRamp();
            int cx = Mathf.RoundToInt((float)ramp.LipX / ChunkSize);
            yield return Build(cx, Mathf.RoundToInt((float)(ramp.FootZ - 30) / ChunkSize), Mathf.RoundToInt((float)(ramp.LipZ + 80) / ChunkSize));

            var heading = new Vector3((float)ramp.DirX, 0f, (float)ramp.DirZ);
            const float back = 12f;
            SnowboardPhysics physics = Rider(Down(ramp.FootX - ramp.DirX * back, ramp.FootZ - ramp.DirZ * back).point, heading, kmh, out _);
            yield return null;
            _manager.StartRun(GameMode.Standard);
            physics.SetSpeedAfterRecovery(kmh);

            bool onDeck = false, flew = false;
            float landed = float.NaN;
            for (int i = 0; i < 360 && float.IsNaN(landed); i++)
            {
                yield return null;
                Vector3 at = physics.transform.position;
                float along = (at.x - (float)ramp.LipX) * heading.x + (at.z - (float)ramp.LipZ) * heading.z;
                if (physics.IsGrounded && physics.GroundCollider != null && physics.GroundCollider.GetComponentInParent<IceDeck>() != null)
                {
                    onDeck = true;
                    Assert.AreEqual(1f, physics.IceAmount, "the deck is ice");
                }
                if (along > 1.5f && !physics.IsGrounded) flew = true;
                if (flew && physics.IsGrounded) landed = along;
            }
            Assert.IsTrue(onDeck, "it rode the ramp");
            Assert.IsTrue(flew, "it left the lip");
            Assert.That(landed, Is.InRange((float)(BoulderCreeks.RocksTo - BoulderCreeks.RampLip), (float)(BoulderCreeks.LandingTo - BoulderCreeks.RampLip)),
                "down past the rocks, on the clear landing");
        }

        [UnityTest]
        public IEnumerator APlainDeck_IsNotIce_UntilItIsMarked()
        {
            GameObject deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(deck);
            deck.transform.position = new Vector3(0f, -0.5f, 0f);
            deck.transform.localScale = new Vector3(60f, 1f, 60f);
            Physics.SyncTransforms();

            foreach (bool ice in new[] { false, true })
            {
                if (ice) deck.AddComponent<IceDeck>();
                SnowboardPhysics physics = Rider(Vector3.zero, Vector3.forward, 0f, out _);
                yield return null;
                _manager.StartRun(GameMode.Standard);
                for (int i = 0; i < 20; i++) yield return null;
                Assert.IsTrue(physics.IsGrounded);
                Assert.AreEqual(ice ? 1f : 0f, physics.IceAmount);
                Object.DestroyImmediate(physics.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator AThroughCreek_IsIceFromBankToBank_WithNothingInTheWay()
        {
            yield return Build(0, Middle - 1, Middle + 1);
            double start = CourseMap.SectionStart(CourseSection.Boulders, 0);
            int places = 0, banked = 0;
            for (double z = start + 120; z < start + 700; z += 6)
            {
                double x = BoulderFieldLayout.NearestCreekX(Seed, 0, z);
                if (System.Math.Abs(x) > 115) continue;
                foreach (double off in new[] { -2.0, 0.0, 2.0 })
                {
                    RaycastHit hit = Down(x + off, z);
                    Assert.IsNotNull(hit.collider.GetComponent<TerrainChunk>(), $"{hit.collider.name} stands in the creek at v {z - start:F0}");
                }
                Assert.IsTrue(GlacierLayout.IceAmount(Seed, _terrain.Features, x, z) > 0, $"no ice at v {z - start:F0}");

                // The banks stand higher than the bed, but where the creek runs over a rise of the slope's own
                places++;
                float bed = Down(x, z).point.y;
                double half = BoulderCreeks.MaxWidth * 0.5 + BoulderCreeks.Bank;
                if (Mathf.Max(Down(x - half, z).point.y, Down(x + half, z).point.y) > bed + 0.5f) banked++;
            }
            Assert.Greater(places, 50);
            Assert.GreaterOrEqual(banked, places * 0.9, "it lies in a bed of its own");
        }
    }
}
