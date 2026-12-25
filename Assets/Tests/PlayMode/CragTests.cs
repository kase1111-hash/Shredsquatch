using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Shredsquatch.Core;
using Shredsquatch.Npc;
using Shredsquatch.Player;
using Shredsquatch.Terrain;
using Shredsquatch.Wildlife;
using PlayerInput = Shredsquatch.Player.PlayerInput;

namespace Shredsquatch.Tests.PlayMode
{
    /// <summary>
    /// The crags on real chunks: rock to crash into and nothing to ride on, drawn in no more than three
    /// parts, gone with their chunk; a rider at 100 km/h who runs onto one's uphill point slides past
    /// it on their feet, and one who rides between the legs of an arch, a split boulder or a tunnel comes out below with the coins. The ones that are
    /// ridden, a ledge and the Great Table, carry a rider to their end and let them down on their feet, and the Bridge is open underneath. A generator that builds only the chunks it is asked for; every frame is 1/60 s.
    /// </summary>
    [TestFixture]
    public class CragTests : InputTestFixture
    {
        private const int Seed = 42;
        private const float ChunkSize = 256f;
        private const string CoinName = "TestCoin";

        private readonly List<GameObject> _made = new List<GameObject>();
        private float _savedCaptureDeltaTime;
        private GameManager _manager;
        private TerrainGenerator _terrain;
        private Transform _rider;
        private bool _fell;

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

        // How far down it a crag comes to its full width, and where it begins to close again
        private static double Shoulder(Crag c) => c.Shoulder;
        private static double Hip(Crag c) => c.Hip;

        // An old ridge of the open mountain, in the middle of a chunk's width so that one column of chunks holds the ride past it,
        // and at its full width for two of its solid's steps (4 m) or more
        private static Crag OneCrag()
        {
            var found = new List<Crag>();
            CragLayout.InRect(Seed, new TerrainFeatureSettings(), -1500, 2000, 1500, 8000, found);
            foreach (Crag c in found)
            {
                if (c.Style == CragStyle.Ridge && System.Math.Abs(c.X - System.Math.Round(c.X / ChunkSize) * ChunkSize) < 70 && Hip(c) - Shoulder(c) > 8) return c;
            }
            Assert.Fail("no crag to test on");
            return default;
        }

        // An arch or a split boulder of the open mountain, its opening well inside a column of chunks
        private static Crag OnePair(CragStyle style)
        {
            var found = new List<Crag>();
            CragLayout.InRect(Seed, new TerrainFeatureSettings(), -3000, 1500, 3000, 8000, found);
            foreach (Crag c in found)
            {
                if (c.Style == style && System.Math.Abs(c.X - System.Math.Round(c.X / ChunkSize) * ChunkSize) < 90) return c;
            }
            Assert.Fail("no " + style + " to test on");
            return default;
        }

        private MethodInfo Hidden(string name, params System.Type[] takes)
        {
            MethodInfo method = typeof(TerrainGenerator).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, takes, null);
            Assert.IsNotNull(method, "TerrainGenerator." + name);
            return method;
        }

        private void Set(string field, object value)
        {
            FieldInfo f = typeof(TerrainGenerator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(f, "TerrainGenerator." + field);
            f.SetValue(_terrain, value);
        }

        // The chunks from 90 m above the crag to 40 m below it, and their crags finished. scene: on the game scene's own mountain. A
        // TerrainGenerator with nothing set makes a far rougher one, whose bumps bury a deck by up to 11 m, and its snow is not on the Ground layer
        private IEnumerator Build(Crag c, bool scene = false)
        {
            _terrain = Make("TerrainGenerator").AddComponent<TerrainGenerator>();
            if (scene)
            {
                Set("_chunkResolution", 65);
                Set("_heightMultiplier", 50f);
                Set("_noiseScale", 200f);
            }
            _terrain.SetSeed(Seed);
            yield return null;

            GameObject coin = Make(CoinName);
            coin.transform.position = new Vector3(0f, -500f, 0f);
            Set("_coinPrefab", coin);

            MethodInfo generate = Hidden("GenerateChunk", typeof(Vector2Int));
            int cx = Mathf.RoundToInt((float)c.X / ChunkSize);
            int first = Mathf.RoundToInt(((float)c.Z - 90f) / ChunkSize), last = Mathf.RoundToInt((float)(c.Z + c.Down + 40) / ChunkSize);
            for (int cz = first; cz <= last; cz++) generate.Invoke(_terrain, new object[] { new Vector2Int(cx, cz) });
            if (scene)
            {
                // As the scene's chunk prefab has it
                foreach (TerrainChunk chunk in Object.FindObjectsByType<TerrainChunk>(FindObjectsSortMode.None)) chunk.gameObject.layer = LayerMask.NameToLayer("Ground");
            }
            yield return Finish();
        }

        private IEnumerator Finish()
        {
            MethodInfo carryOn = Hidden("Crags_Continue"), greatOnes = Hidden("GreatRocks_Continue");
            for (int i = 0; i < 24; i++)
            {
                carryOn.Invoke(_terrain, null);
                greatOnes.Invoke(_terrain, null);
            }
            yield return null;
            Physics.SyncTransforms();
        }

        // From 2.5 m beside it: a loose rock may lie 3 m off (CragLayout.RockGap)
        private RaycastHit Across(Crag c, int side)
        {
            float z = (float)(c.Z + 0.5 * (Shoulder(c) + Hip(c))), x = (float)c.X + side * ((float)c.HalfWidth + 2.5f);
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            Assert.IsTrue(Physics.Raycast(new Vector3(x, y + 1f, z), new Vector3(-side, 0f, 0f), out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore),
                "nothing solid where the crag should be");
            return hit;
        }

        [UnityTest]
        public IEnumerator ACrag_IsRockToHit_DrawnInThreeParts_AndGoesWithItsChunk()
        {
            Crag c = OneCrag();
            yield return Build(c);

            RaycastHit hit = Across(c, 1);
            Assert.AreEqual(RockFaceBuilder.SolidName, hit.collider.name);
            Assert.IsTrue(hit.collider.CompareTag("Rock"));
            Assert.AreEqual(LayerMask.NameToLayer("Obstacles"), hit.collider.gameObject.layer);
            Assert.Less(Mathf.Abs(hit.normal.y), 0.1f, "upright at a rider's height");
            Assert.AreEqual((float)(c.X + c.HalfWidth), hit.point.x, 0.05f, "where the layout says");
            Assert.AreEqual((float)(c.X - c.HalfWidth), Across(c, -1).point.x, 0.05f);
            Assert.IsNotNull(hit.collider.GetComponentInParent<LodgeWall>(), "judged by the speed into it");

            RockFaceBuilder crag = hit.collider.GetComponentInParent<RockFaceBuilder>();
            Assert.AreEqual(1, crag.GetComponentsInChildren<Collider>(true).Length, "nothing on it to ride on");
            MeshRenderer[] parts = crag.GetComponentsInChildren<MeshRenderer>(true);
            Assert.That(parts.Length, Is.InRange(2, 3), "rock, dark rock and snow");
            foreach (MeshRenderer part in parts)
            {
                Assert.LessOrEqual(part.bounds.max.x, (float)(c.X + c.HalfWidth) + 0.2f, part.name + " stands out of the solid");
                Assert.GreaterOrEqual(part.bounds.min.x, (float)(c.X - c.HalfWidth) - 0.2f, part.name + " stands out of the solid");
            }

            // Gone with its chunk, and there again with it
            Mesh solid = ((MeshCollider)hit.collider).sharedMesh;
            var coord = new Vector2Int(Mathf.RoundToInt((float)c.X / ChunkSize), Mathf.FloorToInt((float)(c.Z / ChunkSize) + 0.5f));
            Hidden("UnloadChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { coord });
            yield return null;
            yield return null;
            Assert.IsTrue(crag == null, "the crag goes with its chunk");
            Assert.IsTrue(solid == null, "and so does its collider's mesh");
            Hidden("GenerateChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { coord });
            yield return Finish();
            Assert.AreEqual((float)(c.X + c.HalfWidth), Across(c, 1).point.x, 0.05f, "built the same again");
        }

        [UnityTest]
        public IEnumerator InsideTheRock_IsNoRoomForAnAnimalOrARider()
        {
            Crag c = OneCrag();
            yield return Build(c);

            var wildlife = Make("Wildlife").AddComponent<WildlifeDirector>();
            wildlife.Spawning = false;
            wildlife.SetTerrain(_terrain);
            var riders = Make("NpcRiders").AddComponent<NpcDirector>();
            riders.SetTerrain(_terrain);
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            MethodInfo isClear = typeof(WildlifeDirector).GetMethod("IsClear", hidden), blocked = typeof(NpcDirector).GetMethod("Blocked", hidden);
            Assert.IsNotNull(isClear, "WildlifeDirector.IsClear");
            Assert.IsNotNull(blocked, "NpcDirector.Blocked");

            // Far enough in that a sphere there touches none of the solid's skin
            float x = (float)c.X, z = (float)(c.Z + 0.5 * (Shoulder(c) + Hip(c)));
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            var inside = new Vector3(x, y, z);
            Assert.IsFalse(Physics.CheckSphere(inside + Vector3.up * 1.2f, 1f, LayerMask.GetMask("Obstacles"), QueryTriggerInteraction.Ignore),
                "the skin is hollow, or this proves nothing");
            Assert.IsFalse((bool)isClear.Invoke(wildlife, new object[] { inside, 1f }), "an animal has no room in the rock");
            Assert.IsTrue((bool)blocked.Invoke(riders, new object[] { inside }), "nor has a rider");
        }

        // A rider in a run, on the snow at a place and straight down the hill at this speed
        private IEnumerator SetOff(float startX, float startZ, float kmh)
        {
            GameObject rider = Make("Player");
            _rider = rider.transform;
            rider.SetActive(false);
            rider.tag = "Player";
            Assert.IsTrue(_terrain.TryGetGroundHeight(startX, startZ, out float ground));
            rider.transform.SetPositionAndRotation(new Vector3(startX, ground + 0.1f, startZ), Quaternion.identity);
            var controller = rider.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            rider.AddComponent<PlayerInput>();
            var physics = rider.AddComponent<SnowboardPhysics>();
            rider.AddComponent<JumpController>();
            var crash = rider.AddComponent<CrashHandler>();
            rider.AddComponent<PlayerController>();
            rider.SetActive(true);
            _manager.SetPlayerReference(rider.transform);
            Physics.SyncTransforms();
            yield return null;

            _manager.StartRun(GameMode.Standard);
            for (int i = 0; i < 3; i++) yield return null;
            _fell = false;
            crash.OnRagdollStart += () => _fell = true;
            controller.enabled = false;
            rider.transform.SetPositionAndRotation(new Vector3(startX, ground + 0.1f, startZ), Quaternion.identity);
            controller.enabled = true;
            physics.SetSpeedAfterRecovery(kmh);
        }

        [UnityTest]
        public IEnumerator APair_IsOpenInTheMiddle_WithCoinsDownIt_AndARiderComesOutBelow([Values(CragStyle.Arch, CragStyle.Split, CragStyle.Tunnel)] CragStyle style)
        {
            Crag c = OnePair(style);
            yield return Build(c);

            float x = (float)c.X, z = (float)(c.Z + 0.5 * (Shoulder(c) + Hip(c)));
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            Collider rock = null;
            foreach (int side in new[] { -1, 1 })
            {
                // Along the snow, which need not be level from leg to leg
                Assert.IsTrue(_terrain.TryGetGroundHeight(x + side * (float)c.GapHalf, z, out float foot));
                var way = new Vector3(side * (float)c.GapHalf, foot - y, 0f);
                Assert.IsTrue(Physics.Raycast(new Vector3(x, y + 1f, z), way.normalized, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore), "no leg on side " + side);
                Assert.AreEqual(RockFaceBuilder.SolidName, hit.collider.name);

                // The solid has a row every 4 m, so at the widest it may cut a corner, and never the other way
                Assert.That(Mathf.Abs(hit.point.x - x), Is.InRange((float)c.GapHalf - 0.1f, (float)c.GapHalf + 0.5f));
                Assert.AreNotSame(rock, hit.collider, "a collider to each leg");
                rock = hit.collider;
            }
            Assert.AreEqual(style == CragStyle.Split ? 2 : 3, rock.GetComponentInParent<RockFaceBuilder>().GetComponentsInChildren<Collider>(true).Length);

            int coins = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(CoinName) || Mathf.Abs(t.position.x - x) > 0.1f || t.position.z < (float)c.Z || t.position.z > (float)(c.Z + c.Length)) continue;
                coins++;
                Assert.IsTrue(_terrain.TryGetGroundHeight(t.position.x, t.position.z, out float snow));
                Assert.AreEqual(snow + Constants.Powerup.CoinLift, t.position.y, 0.05f);
            }
            Assert.AreEqual(CragLayout.GapCoins, coins);

            yield return SetOff(x + 1f, (float)c.Z - 22f, 110f);
            float past = (float)(c.Z + c.Length) + 5f, off = 0f;
            for (int i = 0; i < 600 && _rider.position.z < past && !_fell; i++)
            {
                yield return null;
                if (_rider.position.z > (float)c.Z && _rider.position.z < (float)(c.Z + c.Length)) off = Mathf.Max(off, Mathf.Abs(_rider.position.x - x));
            }
            Assert.IsFalse(_fell, "a wipeout in the way through");
            Assert.GreaterOrEqual(_rider.position.z, past, "held in it");
            Assert.Less(off, (float)c.GapHalf - 0.3f, "clear of both legs, wherever the slope took them");
        }

        [UnityTest]
        public IEnumerator At100Kmh_OntoItsPoint_TheRiderSlidesPast([Values(-1.5f, 0f, 0.8f, 2f)] float beside)
        {
            Crag c = OneCrag();
            yield return Build(c);

            yield return SetOff((float)c.X + beside, (float)c.Z - 22f, 100f);

            float past = (float)(c.Z + c.Length) + 5f;
            for (int i = 0; i < 600 && _rider.position.z < past && !_fell; i++) yield return null;
            Assert.IsFalse(_fell, "a wipeout on the point, at " + (_rider.position.z - (float)c.Z) + " m down it");
            Assert.GreaterOrEqual(_rider.position.z, past, "held at " + (_rider.position - new Vector3((float)c.X, 0f, (float)c.Z)));
        }

        // How much the snow above a rock leans to one side, over the metres a rider comes down to it (without the ground's own noise)
        private static double Lean(Crag c)
        {
            var s = new TerrainFeatureSettings();
            double most = 0;
            for (double u = -24; u <= 6; u += 3) most = System.Math.Max(most, System.Math.Abs(TerrainFeatures.HeightOffset(Seed, s, c.X + 4, c.Z + u) - TerrainFeatures.HeightOffset(Seed, s, c.X - 4, c.Z + u)));
            return most;
        }

        // The ledge of the open mountain with the levelest way onto it, well inside a column of chunks
        private static Crag OneLedge()
        {
            var found = new List<Crag>();
            CragLayout.InRect(Seed, new TerrainFeatureSettings(), -3000, 1500, 3000, 8000, found);
            Crag best = default;
            foreach (Crag c in found)
            {
                if (c.Style != CragStyle.Ledge || System.Math.Abs(c.X - System.Math.Round(c.X / ChunkSize) * ChunkSize) > 90) continue;
                if (!(best.Length > 0) || Lean(c) < Lean(best)) best = c;
            }
            Assert.Greater(best.Length, 0, "no ledge to test on");
            return best;
        }

        private static GreatRock OneGreatRock(GreatRockKind kind)
        {
            var found = new List<GreatRock>();
            GreatRockLayout.InRect(Seed, new TerrainFeatureSettings(), -4000, 1500, 4000, 8300, found);
            GreatRock best = default;
            foreach (GreatRock rock in found)
            {
                Crag c = rock.Shape;
                if (rock.Kind != kind || System.Math.Abs(c.X - System.Math.Round(c.X / ChunkSize) * ChunkSize) > 90) continue;
                if (!(best.Shape.Length > 0) || Lean(c) < Lean(best.Shape)) best = rock;
            }
            Assert.Greater(best.Shape.Length, 0, "no " + kind + " to test on");
            return best;
        }

        // What a ride over a deck was: the metres of it ridden, and how high over the snow the rider got
        private float _ridden, _highest;

        // Rides on until past a place, and counts what was underfoot
        private IEnumerator RideOver(float past)
        {
            var physics = _rider.GetComponent<SnowboardPhysics>();
            _ridden = _highest = 0f;
            float last = _rider.position.z;
            for (int i = 0; i < 900 && _rider.position.z < past && !_fell; i++)
            {
                yield return null;
                if (physics.IsGrounded && physics.GroundCollider != null && physics.GroundCollider.name == RockFaceBuilder.CapName) _ridden += _rider.position.z - last;
                last = _rider.position.z;
                if (_terrain.TryGetGroundHeight(_rider.position.x, last, out float snow)) _highest = Mathf.Max(_highest, _rider.position.y - snow);
            }
        }

        // The coins on a rock, each lying over what is ridden there: its deck, or the snow where that is higher. Seen from above, so that none is under it
        private int CoinsOnTheDeck(Crag c)
        {
            int coins = 0;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith(CoinName) || !c.Covers(t.position.x, t.position.z, 0)) continue;
                coins++;
                Assert.IsTrue(Physics.Raycast(t.position + 20f * Vector3.up, Vector3.down, out RaycastHit under, 40f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore), "nothing under a coin");
                Assert.AreEqual(Constants.Powerup.CoinLift, t.position.y - under.point.y, 0.2f, "over what is ridden there, " + under.collider.name);
            }
            return coins;
        }

        [UnityTest]
        public IEnumerator OverALedge_TheRiderIsCarriedToItsEnd_AndComesDownOnTheirFeet([Values(40f, 100f)] float kmh)
        {
            Crag c = OneLedge();
            yield return Build(c, true);

            Assert.Greater(CoinsOnTheDeck(c), 4, "coins that lead over it");
            Collider deck = null;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3((float)c.X, 5000f, (float)(c.Z + 0.6 * c.Length)), Vector3.down, 10000f, LayerMask.GetMask("Ground"), QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.name == RockFaceBuilder.CapName) deck = hit.collider;
            }
            Assert.IsNotNull(deck, "nothing to ride on");
            Assert.IsNotNull(RoofDeck.Of(deck), "what looks for the snow looks through it");
            Assert.IsNotNull(deck.GetComponent<SignedDeck>(), "it pulls like snow, and whoever falls on it gets up on it");

            yield return SetOff((float)c.X, (float)c.Z - 14f, kmh);
            float past = (float)(c.Z + c.Down) + 5f;
            yield return RideOver(past);
            Assert.IsFalse(_fell, "a wipeout on it, at " + (_rider.position.z - (float)c.Z) + " m down it");
            Assert.GreaterOrEqual(_rider.position.z, past, "held at " + (_rider.position - new Vector3((float)c.X, 0f, (float)c.Z)));
            Assert.Greater(_ridden, 0.5f * (float)c.Length, "ridden for most of it");
            Assert.Greater(_highest, 1.5f, "and it ends in a hop");
        }

        [UnityTest]
        public IEnumerator DownTheGreatTable_StepByStep_NobodyFalls([Values(30f, 70f)] float kmh)
        {
            GreatRock rock = OneGreatRock(GreatRockKind.Table);
            Crag c = rock.Shape;
            yield return Build(c, true);

            Assert.Greater(CoinsOnTheDeck(c), 8, "coins from step to step");
            yield return SetOff((float)c.X, (float)c.Z - 14f, kmh);
            float past = (float)(c.Z + c.Down) + 5f;
            yield return RideOver(past);
            Assert.IsFalse(_fell, "a wipeout on it, at " + (_rider.position.z - (float)c.Z) + " m down it");
            Assert.GreaterOrEqual(_rider.position.z, past, "held at " + (_rider.position - new Vector3((float)c.X, 0f, (float)c.Z)));
            Assert.Greater(_ridden, (kmh < 50f ? 0.5f : 0.3f) * (float)c.Length, "on its decks between the hops");
            Assert.Greater(_highest, 3f);
        }

        [UnityTest]
        public IEnumerator UnderTheBridge_AndThroughTheOthers_TheWayIsOpen_AndTheRockGoesWithItsChunk([Values(GreatRockKind.Bridge, GreatRockKind.Eye, GreatRockKind.Organ)] GreatRockKind kind)
        {
            GreatRock rock = OneGreatRock(kind);
            Crag c = rock.Shape;
            yield return Build(c);

            float x = (float)c.X, z = (float)(c.Z + 0.55 * c.Length);
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            Assert.IsTrue(Physics.Raycast(new Vector3(x, y + 1f, z), Vector3.up, out RaycastHit bow, 60f, ~0, QueryTriggerInteraction.Ignore), "no bow overhead");
            Assert.Greater(bow.distance, 12f, "room for any jump");
            RockFaceBuilder built = bow.collider.GetComponentInParent<RockFaceBuilder>();
            Assert.IsNotNull(built.GetComponentInParent<LodgeWall>(), "judged by the speed into it");
            Assert.That(built.GetComponentsInChildren<MeshRenderer>(true).Length, Is.InRange(2, 4));

            yield return SetOff(x + 1f, (float)c.Z - 22f, 100f);
            float past = (float)(c.Z + c.Length) + 5f;
            yield return RideOver(past);
            Assert.IsFalse(_fell, "a wipeout under it");
            Assert.GreaterOrEqual(_rider.position.z, past, "held under it");

            Hidden("UnloadChunk", typeof(Vector2Int)).Invoke(_terrain, new object[] { new Vector2Int(Mathf.RoundToInt((float)c.X / ChunkSize), Mathf.FloorToInt((float)(c.Z / ChunkSize) + 0.5f)) });
            yield return null;
            yield return null;
            Assert.IsTrue(built == null, "the rock goes with the chunk its point is in");
        }

        [UnityTest]
        public IEnumerator PastTheSpire_AndUnderTheToadstoolsBrim_TheWayIsOpen([Values(GreatRockKind.Spire, GreatRockKind.Toadstool)] GreatRockKind kind)
        {
            GreatRock rock = OneGreatRock(kind);
            Crag c = rock.Shape;
            yield return Build(c);

            float x = (float)(c.X + rock.Side * (c.HalfWidth + (rock.Brim > 0 ? GreatRock.BrimCoins : GreatRock.FlankCoins))), z = (float)(c.Z + 0.5 * c.Length);
            Assert.IsTrue(_terrain.TryGetGroundHeight(x, z, out float y));
            bool under = Physics.Raycast(new Vector3(x, y + 1f, z), Vector3.up, out RaycastHit brim, 60f, ~0, QueryTriggerInteraction.Ignore);
            Assert.AreEqual(rock.Brim > 0, under, "a brim overhead, or open sky");
            if (under) Assert.Greater(brim.distance, 9f, "room for a jump");

            yield return SetOff(x, (float)c.Z - 22f, 80f);
            float past = (float)(c.Z + c.Length) + 5f;
            yield return RideOver(past);
            Assert.IsFalse(_fell, "a wipeout beside it");
            Assert.GreaterOrEqual(_rider.position.z, past, "held beside it");
        }
    }
}
